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
    private CCitadelPlayerPawn? _practiceBot;
    private CCitadelPlayerController? _practiceOwner;
    private bool _botAiWasEnabled;
    private bool _botAiChanged;
    private int _nextBotOrderTick;
    private int _botOrbitSign = 1;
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
        var hit = BulletTrace(start, end, pawn);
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

    [Command("practicebot", Description = "Spawn one easy AI hero bot for beam practice")]
    public void SpawnPracticeBot(CCitadelPlayerController caller)
    {
        var pawn = caller.GetHeroPawn();
        if (pawn == null || !pawn.IsValid || pawn.Health <= 0)
        {
            caller.PrintToConsole("[beamprobe] Spawn a hero before adding a practice bot.");
            return;
        }
        if (_practiceBot is { IsValid: true })
        {
            caller.PrintToConsole("[beamprobe] A practice bot is already present. Use /removebot first.");
            return;
        }

        var forwardSpot = pawn.Position + Forward(pawn.ViewAngles) * 600f;
        var spawn = Nav.GetNearestPoint(forwardSpot, maxDistance: 250f)
                    ?? Nav.GetRandomPoint(pawn.Position, 300f, 800f);
        if (spawn == null)
        {
            caller.PrintToConsole("[beamprobe] No nearby walkable bot spawn was found.");
            return;
        }
        int enemyTeam = pawn.TeamNum == 2 ? 3 : 2;
        var bot = Bots.Add(Heroes.Inferno, enemyTeam, spawn.Value,
                           BotDifficulty.Easy, assignLane: false);
        if (bot == null)
        {
            caller.PrintToConsole("[beamprobe] The server could not add a bot.");
            return;
        }

        _botAiWasEnabled = Bots.AiEnabled;
        if (!Bots.SetAiEnabled(false))
        {
            if (bot.Controller is { IsValid: true } failedController)
                Server.Kick(failedController.Slot);
            caller.PrintToConsole("[beamprobe] Bot movement control is unavailable on this map.");
            return;
        }
        _botAiChanged = true;
        _practiceBot = bot;
        _practiceOwner = caller;
        _nextBotOrderTick = 0;
        caller.PrintToConsole("[beamprobe] Practice bot spawned. It will move near you. Type /beamprobe, then fire at it.");
        Console.WriteLine($"[beamprobe] practice bot spawned entity={bot.EntityIndex} team={enemyTeam} at {Fmt(spawn.Value)}");
    }

    [Command("removebot", Description = "Remove the beam practice bot")]
    public void RemovePracticeBot(CCitadelPlayerController caller)
    {
        if (_practiceBot?.Controller is not { } controller || !controller.IsValid)
        {
            _practiceBot = null;
            caller.PrintToConsole("[beamprobe] No practice bot is present.");
            return;
        }

        Server.Kick(controller.Slot);
        _practiceBot = null;
        _practiceOwner = null;
        RestoreBotAi();
        caller.PrintToConsole("[beamprobe] Practice bot removed.");
    }

    public override void OnProcessUsercmds(ProcessUsercmdsEvent args)
    {
        if (_practiceBot is { IsValid: true } bot &&
            bot.Controller?.Slot == args.PlayerSlot)
        {
            DrivePracticeBot(args, bot);
            return;
        }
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
        UpdatePracticeBotGoal();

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
            var trace = BulletTrace(start, end, pawn);
            if (_practiceBot is { IsValid: true } bot &&
                _lastTick - state.LastBotDiagnosticTick >= 60)
            {
                state.LastBotDiagnosticTick = _lastTick;
                var heroTrace = BulletTrace(start, end, pawn,
                    InteractionLayer.Solid | InteractionLayer.Hitbox |
                    InteractionLayer.CitadelUnitHero | InteractionLayer.Player);
                var toBot = bot.EyePosition - start;
                float distance = toBot.Length();
                float aim = distance > 0f
                    ? Vector3.Dot(Vector3.Normalize(toBot), Forward(pawn.ViewAngles))
                    : 0f;
                Console.WriteLine(
                    $"[beamprobe:botdiag] bot={bot.EntityIndex} botpos={Fmt(bot.Position)} distance={distance:F1} aim={aim:F3} " +
                    $"base={TraceSummary(trace)} hero={TraceSummary(heroTrace)}");
            }
            if (trace.Trace.StartInSolid)
            {
                StopBeam(state);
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

    public override void OnUnload()
    {
        foreach (var state in _players.Values)
            StopBeam(state);
        _players.Clear();
        if (_practiceBot?.Controller is { IsValid: true } controller)
            Server.Kick(controller.Slot);
        _practiceBot = null;
        _practiceOwner = null;
        RestoreBotAi();
    }

    public override void OnStartupServer()
    {
        // The saved wall path and entity handles belong to the old map.
        foreach (var state in _players.Values)
            StopBeam(state);
        _players.Clear();
        _wall = null;
        _practiceBot = null;
        _practiceOwner = null;
        RestoreBotAi();
        _wallWasValid = false;
        _lastTick = -1;
    }

    private void RestoreBotAi()
    {
        if (_botAiChanged)
            Bots.SetAiEnabled(_botAiWasEnabled);
        _botAiChanged = false;
    }

    private void UpdatePracticeBotGoal()
    {
        if (_lastTick < _nextBotOrderTick ||
            _practiceBot is not { IsValid: true } bot ||
            _practiceOwner?.GetHeroPawn() is not { IsValid: true } target ||
            bot.BotBrain is not { } brain)
            return;

        _nextBotOrderTick = _lastTick + 128;
        var away = bot.Position - target.Position;
        away.Z = 0f;
        if (away.LengthSquared() < 1f)
            away = Forward(target.ViewAngles);
        away.Z = 0f;
        away = Vector3.Normalize(away);
        var tangent = new Vector3(-away.Y, away.X, 0f) * _botOrbitSign;
        _botOrbitSign = -_botOrbitSign;
        var desired = target.Position + away * 450f + tangent * 250f;
        var goal = Nav.GetNearestPoint(desired, maxDistance: 250f)
                   ?? Nav.GetRandomPoint(target.Position, 300f, 700f);
        if (goal is { } point)
            brain.MoveTo(point, run: true, tolerance: 50f);
    }

    private void DrivePracticeBot(ProcessUsercmdsEvent args, CCitadelPlayerPawn bot)
    {
        var target = _practiceOwner?.GetHeroPawn();
        if (args.Paused || target == null || !target.IsValid || target.Health <= 0)
            return;

        var brain = bot.BotBrain;
        float distance = Vector3.Distance(bot.EyePosition, target.EyePosition);
        var shot = distance <= 900f
            ? BulletTrace(bot.EyePosition, target.EyePosition, bot)
            : default;
        bool clear = distance <= 900f && !shot.Trace.StartInSolid &&
                     (!shot.DidHit ||
                      shot.Trace.HitEntity?.EntityHandle == target.EntityHandle);
        foreach (var cmd in args.Usercmds)
        {
            if (brain?.ApplyMovement(cmd, target.EyePosition) != true)
                Bots.SetMoveInput(cmd, bot, bot.Position, target.EyePosition);
            if (clear && cmd.Base?.ButtonsPb is { } buttons)
            {
                const ulong attack = (ulong)InputButton.Attack;
                buttons.Buttonstate1 |= attack;
                buttons.Buttonstate2 |= attack;
            }
        }
    }

    private bool WallIsValid()
    {
        if (_wall is not { } wall)
            return true;
        if (!wall.Pawn.IsValid)
            return false;
        var hit = BulletTrace(wall.Start, wall.End, wall.Pawn);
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
        if (_practiceBot is { IsValid: true } bot &&
            hit.EntityHandle == bot.EntityHandle)
            return "target:bot";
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

    private static TraceResult BulletTrace(Vector3 start, Vector3 end, CBaseEntity pawn,
        InteractionLayer mask = InteractionLayer.Solid | InteractionLayer.Hitbox)
    {
        var trace = CGameTrace.Create();
        Trace.SimpleTrace(start, end, RayType_t.Line, RnQueryObjectSet.All,
            mask, InteractionLayer.None, InteractionLayer.None,
            CollisionGroup.CitadelBullet, ref trace, pawn);
        return new TraceResult
        {
            HitPosition = start + (end - start) * trace.Fraction,
            Fraction = trace.Fraction,
            DidHit = trace.DidHit,
            Trace = trace
        };
    }

    private static string TraceSummary(TraceResult trace)
    {
        var entity = trace.Trace.HitEntity;
        return $"hit={trace.DidHit},solid={trace.Trace.StartInSolid}," +
               $"fraction={trace.Fraction:F3},entity={entity?.EntityIndex.ToString() ?? "none"}," +
               $"name={entity?.DesignerName ?? "none"}";
    }

    private static string Fmt(Vector3 value) =>
        $"{value.X:F1},{value.Y:F1},{value.Z:F1}";

    private sealed class ProbeState
    {
        public CCitadelPlayerPawn? Pawn;
        public CBeam? Beam;
        public bool Firing;
        public int LastLogTick;
        public int LastBotDiagnosticTick;
        public string LastResult = "";
    }

    private sealed record WallProbe(Vector3 Start, Vector3 End, Vector3 ExpectedHit,
                                    CCitadelPlayerPawn Pawn);
}
