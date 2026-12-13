using System.Drawing;
using System.Numerics;
using DeadworksManaged.Api;

namespace LightningArena.BeamProbe;

/// <summary>
/// Private-server diagnostic for input, trace contact, and a replicated line.
/// It does not change damage or score a duel.
/// </summary>
public sealed class BeamProbePlugin : DeadworksPluginBase
{
    public override string Name => "Lightning Arena Beam Probe";

    private const float Range = 1259.84f;
    private const float WallTolerance = 24f;
    private readonly Dictionary<int, ProbeState> _players = [];
    private WallProbe? _wall;
    private int _lastTick = -1;
    private bool _wallWasValid;

    [Command("beamwall", Description = "Aim at a fixed solid wall to calibrate the beam probe")]
    public void CalibrateWall(CCitadelPlayerController caller)
    {
        var pawn = caller.GetHeroPawn();
        if (pawn == null || !pawn.IsValid || pawn.Health <= 0)
        {
            caller.PrintToConsole("[beamprobe] Spawn a hero before calibrating.");
            return;
        }

        var start = pawn.EyePosition;
        var end = start + Forward(pawn.ViewAngles) * Range;
        var hit = Trace.Ray(start, end, ignore: pawn);
        if (!hit.DidHit || hit.Trace.StartInSolid ||
            hit.Trace.HitEntity?.As<CCitadelPlayerPawn>() != null)
        {
            caller.PrintToConsole("[beamprobe] Aim at a nearby fixed wall and retry.");
            return;
        }

        _wall = new WallProbe(start, end, hit.HitPosition, pawn);
        _wallWasValid = true;
        caller.PrintToConsole("[beamprobe] Wall probe saved. Keep this path clear of players.");
        Console.WriteLine($"[beamprobe] wall tick={GlobalVars.TickCount} hit={Fmt(hit.HitPosition)}");
    }

    [Command("beamprobe", Description = "Toggle the private beam contact diagnostic")]
    public void Toggle(CCitadelPlayerController caller)
    {
        if (_players.Remove(caller.Slot, out var existing))
        {
            StopBeam(existing);
            caller.PrintToConsole("[beamprobe] Off.");
            return;
        }

        _players[caller.Slot] = new ProbeState();
        caller.PrintToConsole("[beamprobe] On. Hold primary fire; server trace results go to the server log.");
    }

    public override void OnProcessUsercmds(ProcessUsercmdsEvent args)
    {
        if (!_players.TryGetValue(args.PlayerSlot, out var state))
            return;

        var pawn = args.Controller?.GetHeroPawn();
        if (args.Paused || pawn == null || !pawn.IsValid || pawn.Health <= 0 ||
            args.Usercmds.Count == 0)
        {
            state.Firing = false;
            state.Pawn = pawn;
            return;
        }

        // Read input before suppressing the native attack. The last command
        // is the most recent held state; a batch is never multiple ticks.
        const ulong attack = (ulong)InputButton.Attack;
        var last = args.Usercmds[^1].Base;
        state.Firing = (last?.ButtonsPb?.Buttonstate1 & attack) != 0;
        state.Pawn = pawn;

        foreach (var usercmd in args.Usercmds)
        {
            var command = usercmd.Base;
            if (command == null)
                continue;
            if (command.ButtonsPb is { } buttons)
            {
                buttons.Buttonstate1 &= ~attack; // held
                buttons.Buttonstate2 &= ~attack; // changed this command
                buttons.Buttonstate3 &= ~attack; // scroll
            }
            foreach (var step in command.SubtickMoves)
                step.Button &= ~attack;
        }
    }

    public override void OnGameFrame(bool simulating, bool firstTick, bool lastTick)
    {
        if (!simulating || !GlobalVars.IsValid || _lastTick == GlobalVars.TickCount)
            return;
        _lastTick = GlobalVars.TickCount;

        bool wallValid = WallIsValid();
        if (wallValid != _wallWasValid)
        {
            Console.WriteLine($"[beamprobe] wall_valid={wallValid} tick={_lastTick}");
            _wallWasValid = wallValid;
        }

        foreach (var (slot, state) in _players)
        {
            var pawn = state.Pawn;
            if (!wallValid || !state.Firing || pawn == null ||
                !pawn.IsValid || pawn.Health <= 0)
            {
                StopBeam(state);
                state.LastResult = "";
                continue;
            }

            var start = pawn.EyePosition;
            var end = start + Forward(pawn.ViewAngles) * Range;
            var trace = Trace.Ray(start, end, ignore: pawn);
            if (trace.Trace.StartInSolid)
            {
                StopBeam(state);
                if (_lastTick - state.LastDiagnosticTick >= 60)
                {
                    state.LastDiagnosticTick = _lastTick;
                    var hitbox = Trace.Ray(start, end, InteractionLayer.Hitbox, pawn);
                    var world = Trace.Ray(start, end,
                        InteractionLayer.Solid | InteractionLayer.WorldGeometry, pawn);
                    var ahead = Trace.Ray(start + Forward(pawn.ViewAngles) * 48f,
                        end, ignore: pawn);
                    var bullet = BulletTrace(start, end, pawn);
                    var blocker = trace.Trace.HitEntity;
                    Console.WriteLine(
                        $"[beamprobe:diag] slot={slot} pawn={pawn.EntityIndex} pos={Fmt(pawn.Position)} eye={Fmt(start)} " +
                        $"blocker={blocker?.DesignerName ?? "none"} owner={trace.Trace.ShapeAttributes.OwnerId} " +
                        $"group={trace.Trace.ShapeAttributes.CollisionGroup} layer={trace.Trace.ShapeAttributes.InteractsAs} " +
                        $"default={TraceSummary(trace)} hitbox={TraceSummary(hitbox)} " +
                        $"world={TraceSummary(world)} ahead={TraceSummary(ahead)} bullet={TraceSummary(bullet)}");
                }
                Log(slot, state, "invalid:start-in-solid", start);
                continue;
            }

            var point = trace.DidHit ? trace.HitPosition : end;
            string result = Classify(slot, trace);
            if (state.Beam is not { IsValid: true })
                state.Beam = CBeam.Create(start, point, 2f, Color.Cyan);
            else
                state.Beam.SetEndpoints(start, point);

            Log(slot, state, result, point);
        }
    }

    public override void OnClientDisconnecting(ClientDisconnectedEvent args)
    {
        if (_players.Remove(args.Slot, out var state))
            StopBeam(state);
    }

    public override void OnStartupServer()
    {
        // The saved wall path and entity handles belong to the old map.
        foreach (var state in _players.Values)
            StopBeam(state);
        _players.Clear();
        _wall = null;
        _wallWasValid = false;
        _lastTick = -1;
    }

    private bool WallIsValid()
    {
        if (_wall is not { } wall)
            return true;
        if (!wall.Pawn.IsValid)
            return false;
        var hit = Trace.Ray(wall.Start, wall.End, ignore: wall.Pawn);
        return hit.DidHit && !hit.Trace.StartInSolid &&
               Vector3.Distance(hit.HitPosition, wall.ExpectedHit) <= WallTolerance;
    }

    private string Classify(int shooterSlot, TraceResult trace)
    {
        if (!trace.DidHit)
            return "open";
        var hit = trace.Trace.HitEntity;
        if (hit == null)
            return "obstruction";
        foreach (var (slot, other) in _players)
            if (slot != shooterSlot && other.Pawn is { IsValid: true } pawn &&
                hit.EntityHandle == pawn.EntityHandle)
                return $"target:{slot}";
        return "obstruction";
    }

    private static void StopBeam(ProbeState state)
    {
        if (state.Beam is { IsValid: true } beam)
            beam.Remove();
        state.Beam = null;
    }

    private void Log(int slot, ProbeState state, string result, Vector3 point)
    {
        if (result == state.LastResult && _lastTick - state.LastLogTick < 6)
            return;
        state.LastResult = result;
        state.LastLogTick = _lastTick;
        Console.WriteLine($"[beamprobe] tick={_lastTick} slot={slot} result={result} point={Fmt(point)}");
    }

    private static Vector3 Forward(Vector3 angles)
    {
        float pitch = angles.X * MathF.PI / 180f;
        float yaw = angles.Y * MathF.PI / 180f;
        return new Vector3(MathF.Cos(pitch) * MathF.Cos(yaw),
                           MathF.Cos(pitch) * MathF.Sin(yaw),
                           -MathF.Sin(pitch));
    }

    private static TraceResult BulletTrace(Vector3 start, Vector3 end, CBaseEntity pawn)
    {
        var trace = CGameTrace.Create();
        Trace.SimpleTrace(start, end, RayType_t.Line, RnQueryObjectSet.All,
            InteractionLayer.Solid | InteractionLayer.Hitbox,
            InteractionLayer.None, InteractionLayer.None,
            CollisionGroup.CitadelBullet, ref trace, pawn);
        return new TraceResult
        {
            HitPosition = start + (end - start) * trace.Fraction,
            Fraction = trace.Fraction,
            DidHit = trace.DidHit,
            Trace = trace
        };
    }

    private static string TraceSummary(TraceResult trace) =>
        $"hit={trace.DidHit},solid={trace.Trace.StartInSolid},fraction={trace.Fraction:F3}," +
        $"entity={trace.Trace.HitEntity?.EntityIndex.ToString() ?? "none"}";

    private static string Fmt(Vector3 value) =>
        $"{value.X:F1},{value.Y:F1},{value.Z:F1}";

    private sealed class ProbeState
    {
        public CCitadelPlayerPawn? Pawn;
        public CBeam? Beam;
        public bool Firing;
        public int LastLogTick;
        public int LastDiagnosticTick;
        public string LastResult = "";
    }

    private sealed record WallProbe(Vector3 Start, Vector3 End, Vector3 ExpectedHit,
                                    CCitadelPlayerPawn Pawn);
}
