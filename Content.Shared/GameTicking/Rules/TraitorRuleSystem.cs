using System.Linq;
using System.Text;
using Content.Shared.Antag;
using Content.Shared.Codewords;
using Content.Shared.FixedPoint;
using Content.Shared.GameTicking.Rules.Components;
using Content.Shared.Mind;
using Content.Shared.NPC.Systems;
using Content.Shared.PDA;
using Content.Shared.Random.Helpers;
using Content.Shared.Roles;
using Content.Shared.Roles.Components;
using Content.Shared.Roles.Jobs;
using Robust.Shared.Random;
// Pinwheel-stt
using Content.Shared.Antag.Components;
using Content.Shared.Cuffs.Components;
using Content.Shared.GameTicking.Components;
using Content.Shared.Objectives.Systems;
// Pinwheel-end

namespace Content.Shared.GameTicking.Rules;

public abstract partial class TraitorRuleSystem : GameRuleSystem<TraitorRuleComponent>
{
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private AntagSelectionSystem _antag = default!;
    [Dependency] protected CodewordSystem Codeword = default!;
    [Dependency] private NpcFactionSystem _npcFaction = default!;
    [Dependency] private SharedJobSystem _jobs = default!;
    [Dependency] private SharedMindSystem _mindSystem = default!;
    [Dependency] private SharedRoleSystem _roleSystem = default!;
    [Dependency] private SharedObjectivesSystem _objective = default!; // Pinwheel - traitor remake

    private static readonly Color TraitorCodewordColor = Color.FromHex("#cc3b3b");

    [SubscribeLocalEvent]
    private void AfterEntitySelected(Entity<TraitorRuleComponent> rule, ref AfterAntagEntitySelectedEvent args)
    {
        Log.Debug($"AfterAntagEntitySelected {ToPrettyString(rule)}");
        MakeTraitor(args.EntityUid, rule);
    }

// Pinwheel-stt
    protected override void AppendRoundEndText(Entity<TraitorRuleComponent> rule,
        ref RoundEndTextAppendEvent args)
    {
        base.AppendRoundEndText(rule, ref args);

        if (!GetOutcome(rule, out int outcome))
            return;

        args.AddLine(Loc.GetString($"round-end-win-label-traitor-{outcome}"));
        args.AddLine(Loc.GetString($"round-end-win-desc-traitor-{outcome}"));
        /* this is currently listed by ObjectivesSystem which is #bad
         * but i cba rewriting 3 systems from scratch right now. smiles.
        args.AddLine(
            Loc.GetString("objectives-round-end-result",
                ("count", traitor.TraitorMinds.Count()),
                ("agent", "PLACEHOLDER")
            ));
        */

        if(rule.Comp.GiveCodewords)
            args.AddLine(
                Loc.GetString("traitor-round-end-codewords",
                    ("codewords",
                    string.Join(", ", Codeword.GetCodewords(rule.Comp.CodewordFactionPrototypeId))
                    )
                )
            );

        args.AddLine("");
    }

    /// <summary>
    /// outputs an int from 1 to 5, indicating the scale of the victory.
    /// from traitor major (1) to crew major (5)
    /// returning false means something has went wrong with the calculation
    /// - Are all traitors dead or restrained?
    /// - yes:
    /// -- Are all objectives complete:
    /// -- no:
    /// --- out 5, crew major
    /// -- yes:
    /// --- out 4, crew minor
    /// - no:
    /// -- Are all objectives complete:
    /// -- no:
    /// --- Are more than half of all objectives complete?
    /// --- no:
    /// ---- out 3, neutral
    /// --- yes:
    /// ---- out 2, traitor minor
    /// -- yes:
    /// --- out 1, traitor major
    /// </summary>
    /// <remarks>
    /// this sucks ass
    /// </remarks>
    private bool GetOutcome(Entity<TraitorRuleComponent> ent, out int outcome)
    {
        outcome = 1;

        if (!TryComp(ent, out AntagSelectionComponent? selection))
            return false; // fail if rule ent has no selection

        var minds = _antag.GetAntagMinds((ent.Owner, selection));

        bool thwarted = true;

        int obsTotal = 0;
        int obsDone = 0;

        foreach (var mind in minds)
        {
            if ((!_mindSystem.IsCharacterDeadIc(mind)) ||
                (TryComp<CuffableComponent>(mind.Comp.OwnedEntity, out var cuffed) && cuffed.CuffedHandCount > 0))
                thwarted = false;

            List<EntityUid> obs = mind.Comp.Objectives;

            obsTotal += obs.Count();

            foreach (EntityUid ob in obs)
            {
                float? p = _objective.GetProgress(ob, mind);

                if (p == 1)
                    obsDone += 1;
            }
        }

        // possibly the worst logic i've written in my time writing C#
        switch (thwarted)
        {
            case true:
                outcome = (obsTotal == obsDone) ? 4: 5;
                break;
            case false:
                if (obsTotal == obsDone)
                {
                    outcome = 1;
                    break;
                }
                outcome = (obsDone > (obsTotal * 0.5f)) ? 2 : 3;
                break;
        }

        return true;
    }
// Pinwheel-end

    public bool MakeTraitor(EntityUid traitor, Entity<TraitorRuleComponent> rule)
    {
        Log.Debug($"MakeTraitor {ToPrettyString(traitor)} - start");
        var factionCodewords = Codeword.GetCodewords(rule.Comp.CodewordFactionPrototypeId);

        //Grab the mind if it wasn't provided
        if (!_mindSystem.TryGetMind(traitor, out var mindId, out var mind))
        {
            Log.Debug($"MakeTraitor {ToPrettyString(traitor)}  - failed, no Mind found");
            return false;
        }

        var briefing = "";

        if (rule.Comp.GiveCodewords)
        {
            Log.Debug($"MakeTraitor {ToPrettyString(traitor)} - added codewords flufftext to briefing");
            briefing = Loc.GetString("traitor-role-codewords-short", ("codewords", string.Join(", ", factionCodewords)));
        }

        var issuer = _random.Pick(ProtoMan.Index(rule.Comp.ObjectiveIssuers));

        // Uplink code will go here if applicable, but we still need the variable if there aren't any
        Note[]? code = null;

        if (rule.Comp.GiveUplink)
        {
            Log.Debug($"MakeTraitor {ToPrettyString(traitor)} - Uplink start");
            // Calculate the amount of currency on the uplink.
            var startingBalance = rule.Comp.StartingBalance;
            if (_jobs.MindTryGetJob(mindId, out var prototype))
            {
                if (startingBalance < prototype.AntagAdvantage) // Can't use Math functions on FixedPoint2
                    startingBalance = 0;
                else
                    startingBalance = startingBalance - prototype.AntagAdvantage;
            }

            // Choose and generate an Uplink, and return the uplink code if applicable
            Log.Debug($"MakeTraitor {ToPrettyString(traitor)} - Uplink request start");
            var uplinkParams = RequestUplink(traitor, startingBalance, briefing);
            code = uplinkParams.Item1;
            briefing = uplinkParams.Item2;
            Log.Debug($"MakeTraitor {ToPrettyString(traitor)} - Uplink request completed");
        }

        string[]? codewords = null;
        if (rule.Comp.GiveCodewords)
        {
            Log.Debug($"MakeTraitor {ToPrettyString(traitor)} - set codewords from component");
            codewords = factionCodewords;
        }

        if (rule.Comp.GiveBriefing)
        {
            _antag.SendBriefing(traitor, GenerateBriefing(codewords, code, issuer), null, rule.Comp.GreetSoundNotification);
            Log.Debug($"MakeTraitor {ToPrettyString(traitor)} - Sent the Briefing");
        }

        Log.Debug($"MakeTraitor {ToPrettyString(traitor)} - Adding TraitorMind");
        rule.Comp.TraitorMinds.Add(mindId);

        // Assign briefing
        //Since this provides neither an antag/job prototype, nor antag status/roletype,
        //and is intrinsically related to the traitor role
        //it does not need to be a separate Mind Role Entity
        if (_roleSystem.MindHasRole<TraitorRoleComponent>((mindId, mind), out var traitorRole))
        {
            Log.Debug($"MakeTraitor {ToPrettyString(traitor)} - Add traitor briefing components");
            EnsureComp<RoleBriefingComponent>(traitorRole.Value.Owner, out var briefingComp);
            briefingComp.Briefing = briefing;

            // The mind entity is stored in nullspace with a PVS override for the owner, so only they can see the codewords.
            var codewordComp = EnsureComp<RoleCodewordComponent>(traitorRole.Value);
            Codeword.SetRoleCodewords((traitorRole.Value, codewordComp), factionCodewords.ToList(), TraitorCodewordColor);
        }
        else
        {
            Log.Debug($"MakeTraitor {ToPrettyString(traitor)} - did not get traitor briefing");
        }

        // Change the faction
        Log.Debug($"MakeTraitor {ToPrettyString(traitor)} - Change faction");
        _npcFaction.RemoveFaction(traitor, rule.Comp.NanoTrasenFaction, false);
        _npcFaction.AddFaction(traitor, rule.Comp.SyndicateFaction);

        Log.Debug($"MakeTraitor {ToPrettyString(traitor)} - Finished");
        return true;
    }

    protected virtual (Note[]?, string) RequestUplink(EntityUid traitor, FixedPoint2 startingBalance, string briefing)
    {
        return default;
    }

    // TODO: figure out how to handle this? add priority to briefing event?
    private string GenerateBriefing(string[]? codewords, Note[]? uplinkCode, string? objectiveIssuer = null)
    {
        var sb = new StringBuilder();
        sb.AppendLine(Loc.GetString("traitor-role-greeting", ("corporation", objectiveIssuer ?? Loc.GetString("objective-issuer-unknown"))));
        if (codewords != null)
            sb.AppendLine(Loc.GetString("traitor-role-codewords", ("codewords", string.Join(", ", codewords))));
        if (uplinkCode != null)
            sb.AppendLine(Loc.GetString("traitor-role-uplink-code", ("code", string.Join("-", uplinkCode).Replace("sharp", "#"))));
        else
            sb.AppendLine(Loc.GetString("traitor-role-uplink-implant"));


        return sb.ToString();
    }

}
