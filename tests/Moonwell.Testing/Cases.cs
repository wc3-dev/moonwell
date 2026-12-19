using System;
using System.Collections.Generic;

namespace Moonwell.Testing
{
    /// <summary>Lists the cases, runs them, and prints the results.</summary>
    public static class Cases
    {
        /// <summary>Every case, grouped by file in task order.</summary>
        public static List<Case> All()
        {
            var list = new List<Case>();
            AddFirst(list);
            AddFirst2(list);
            AddAuditTimers(list);
            AddPoolOrder(list);
            AddMiddle(list);
            AddMiddle2(list);
            AddMiddle3(list);
            AddHeroes(list);
            AddEffects(list);
            AddFloatingText(list);
            AddSounds(list);
            AddGroundTiles(list);
            AddQuestsAndCinematics(list);
            AddBoardsAndDialogs(list);
            AddStatsAndScores(list);
            AddStatsEngine(list);
            AddStatsSaving(list);
            AddUnitAbilities(list);
            AddSpells(list);
            AddSummons(list);
            AddUnitStates(list);
            AddResearch(list);
            AddConstruction(list);
            AddShops(list);
            AddInventory(list);
            AddLast(list);
            AddLast2(list);
            AddLast3(list);
            AddLast4(list);
            AddAtApply(list);
            AddHitsAndHeals(list);
            AddStatsPackage(list);
            AddStatsReview(list);
            AddLiveDestructables(list);
            AddCompiler(list);
            AddCompiler2(list);
            AddMaths(list);
            AddInteractions(list);
            AddInteractions2(list);
            AddAuditInteractions(list);
            AddPhysics(list);
            AddPhysics2(list);
            AddPhysics3(list);
            AddTerrain(list);
            AddAuditMaths(list);
            AddAreas(list);
            AddAuditAreas(list);
            AddInput(list);
            AddFrames(list);
            AddLetterCases(list);
            AddFrames2(list);
            AddFrames3(list);
            AddFramesSeveralPeople(list);
            AddFrames4(list);
            AddHudChat(list);
            AddChatBox(list);
            AddSimulationFrames(list);
            AddSimulationInput(list);
            AddLetterbox(list);
            AddAutoPosition(list);
            AddScaledMinimap(list);
            AddKitStats(list);
            AddKitTheme(list);
            AddKitTree(list);
            AddKeys(list);
            AddOrders(list);
            AddSelection(list);
            AddLifecycle(list);
            AddScope(list);
            AddAuditDocs(list);
            AddLog(list);
            AddDay(list);
            AddText(list);
            AddHolds(list);
            AddSpellBuffs(list);
            AddDummies(list);
            AddLoad(list);
            AddShare(list);
            AddPlayerFiles(list);
            AddJson(list);
            AddDebug(list);
            AddDebug2(list);
            AddPlaced(list);
            AddProcgen(list);
            AddAI(list);
            AddAITrees(list);
            AddCombat(list);
            AddAITools(list);
            AddSimulation(list);
            AddAttackTiming(list);
            AddAbilitiesAndControl(list);
            AddUnitPlayerReads(list);
            AddCatchAndOpen(list);
            AddCameraPans(list);
            AddRelease030(list);
            AddRelease031Units(list);
            AddRelease032Gaps(list);
            AddRelease032Pathing(list);
            AddSimulatedPhysics(list);
            AddFlowField(list);
            AddRelease032StatTable(list);
            AddRelease032Cache(list);
            AddProduction(list);
            AddMelee(list);
            return list;
        }

        /// <summary>Adds the cases of a simulation that carries out production (since 0.62.0).</summary>
        private static void AddMelee(List<Case> list)
        {
            list.Add(new Case { Name = "melee.starts-with-no-mine", Run = MeleeCases.StartsWithNoMine });
            list.Add(new Case { Name = "melee.undead-and-elves-with-no-mine", Run = MeleeCases.UndeadAndElvesWithNoMine });
            list.Add(new Case { Name = "melee.starts-by-a-mine", Run = MeleeCases.StartsByAMine });
            list.Add(new Case { Name = "melee.undead-by-a-mine", Run = MeleeCases.UndeadByAMine });
            list.Add(new Case { Name = "melee.steps-turn-off", Run = MeleeCases.StepsTurnOff });
            list.Add(new Case { Name = "melee.starts-a-race-of-its-own", Run = MeleeCases.StartsARaceOfItsOwn });
            list.Add(new Case { Name = "melee.gives-one-town-portal", Run = MeleeCases.GivesOneTownPortal });
            list.Add(new Case { Name = "melee.plays-a-whole-game", Run = MeleeCases.PlaysAWholeGame });
            list.Add(new Case { Name = "melee.crippled-is-revealed", Run = MeleeCases.CrippledIsRevealed });
            list.Add(new Case { Name = "melee.last-building-given-away", Run = MeleeCases.LastBuildingGivenAway });
            list.Add(new Case { Name = "melee.computer-loses", Run = MeleeCases.ComputerLoses });
            list.Add(new Case { Name = "melee.teams-win-together", Run = MeleeCases.TeamsWinTogether });
            list.Add(new Case { Name = "melee.leaver-is-out", Run = MeleeCases.LeaverIsOut });
            list.Add(new Case { Name = "melee.hired-hero-gets-the-scroll", Run = MeleeCases.HiredHeroGetsTheScroll });
            list.Add(new Case { Name = "melee.sold-unit-is-heard", Run = MeleeCases.SoldUnitIsHeard });
            list.Add(new Case { Name = "melee.observer-is-left-out", Run = MeleeCases.ObserverIsLeftOut });
            list.Add(new Case { Name = "melee.computers-allied-at-start", Run = MeleeCases.ComputersAlliedAtStart });
            list.Add(new Case { Name = "melee.computers-allied-victory-first", Run = MeleeCases.ComputersAlliedVictoryFirst });
            list.Add(new Case { Name = "melee.reactions-before-its-start-do-nothing", Run = MeleeCases.ReactionsBeforeItsStartDoNothing });
            list.Add(new Case { Name = "melee.removed-slot-is-not-made-to-lose", Run = MeleeCases.RemovedSlotIsNotMadeToLose });
            list.Add(new Case { Name = "melee.computer-with-no-start-loses", Run = MeleeCases.ComputerWithNoStartLoses });
            list.Add(new Case { Name = "melee.leaver-is-not-refused", Run = MeleeCases.LeaverIsNotRefused });
        }

        private static void AddProduction(List<Case> list)
        {
            list.Add(new Case { Name = "production.off-by-default", Run = ProductionCases.OffByDefault });
            list.Add(new Case { Name = "production.trains-by-the-clock", Run = ProductionCases.TrainsByTheClock });
            list.Add(new Case { Name = "production.queues-one-at-a-time", Run = ProductionCases.QueuesOneAtATime });
            list.Add(new Case { Name = "production.cancel-gives-back", Run = ProductionCases.CancelGivesBack });
            list.Add(new Case { Name = "production.refuses-as-the-game-does", Run = ProductionCases.RefusesAsTheGameDoes });
            list.Add(new Case { Name = "production.waits-for-food", Run = ProductionCases.WaitsForFood });
            list.Add(new Case { Name = "production.hero-tokens", Run = ProductionCases.HeroTokens });
            list.Add(new Case { Name = "production.researches-by-level", Run = ProductionCases.ResearchesByLevel });
            list.Add(new Case { Name = "production.death-gives-back", Run = ProductionCases.DeathGivesBack });
            list.Add(new Case { Name = "production.large-steps-are-the-same", Run = ProductionCases.LargeStepsAreTheSame });
            list.Add(new Case { Name = "production.hand-played-and-unknown", Run = ProductionCases.HandPlayedAndUnknown });
            list.Add(new Case { Name = "production.human-builds", Run = ProductionCases.HumanBuilds });
            list.Add(new Case { Name = "production.build-refusals-and-refunds", Run = ProductionCases.BuildRefusalsAndRefunds });
            list.Add(new Case { Name = "production.rising-building-ends", Run = ProductionCases.RisingBuildingEnds });
            list.Add(new Case { Name = "production.workers-by-race", Run = ProductionCases.WorkersByRace });
            list.Add(new Case { Name = "production.building-upgrades", Run = ProductionCases.BuildingUpgrades });
            list.Add(new Case { Name = "production.workers-take-new-builds", Run = ProductionCases.WorkersTakeNewBuilds });
            list.Add(new Case { Name = "production.any-worker-keeps-it-rising", Run = ProductionCases.AnyWorkerKeepsItRising });
            list.Add(new Case { Name = "production.long-game", Run = ProductionCases.LongGame });
            list.Add(new Case { Name = "production.standing-units-count-when-switched-on", Run = ProductionCases.StandingUnitsCountWhenSwitchedOn });
            list.Add(new Case { Name = "production.reactions-see-the-food-right", Run = ProductionCases.ReactionsSeeTheFoodRight });
            list.Add(new Case { Name = "production.food-follows-the-units", Run = ProductionCases.FoodFollowsTheUnits });
        }

        /// <summary>Adds the cases for release/0.30.0.</summary>
        private static void AddRelease030(List<Case> list)
        {
            list.Add(new Case { Name = "release030.unit-expire-buff", Run = Release030Cases.UnitExpireWithBuffId });
            list.Add(new Case { Name = "release030.ability-permanent", Run = Release030Cases.AbilityPermanentProperty });
            list.Add(new Case { Name = "release030.unit-owner-and-kind", Run = Release030Cases.UnitSetOwnerNoRecolorAndAddKind });
            list.Add(new Case { Name = "release030.map-unit-removed", Run = Release030Cases.MapOnUnitRemoved });
            list.Add(new Case { Name = "release030.unit-exists", Run = Release030Cases.UnitExistsProperty });
            list.Add(new Case { Name = "release030.unit-fly-height-reset", Run = Release030Cases.UnitFlyHeightRateAndReset });
            list.Add(new Case { Name = "release030.unit-current-order-id", Run = Release030Cases.UnitCurrentOrderId });
            list.Add(new Case { Name = "release030.unit-remove-buffs", Run = Release030Cases.UnitRemoveBuffsByPolarity });
            list.Add(new Case { Name = "release030.cast-clears-active-cast", Run = Release030Cases.CastClearsCasterActiveCastOnEnd });
            list.Add(new Case { Name = "release030.tooltip-show-local", Run = Release030Cases.TooltipShowLocal });
            list.Add(new Case { Name = "release030.weather-shown-toggle", Run = Release030Cases.WeatherShownToggle });
            list.Add(new Case { Name = "release030.brain-first-think", Run = Release030Cases.BrainFirstThinkDelay });
            list.Add(new Case { Name = "release030.hit-max-chain", Run = Release030Cases.HitMaxChainConfigurable });
            list.Add(new Case { Name = "release0671.hit-max-chain-limit", Run = Release030Cases.HitMaxChainLimit });
            list.Add(new Case { Name = "release030.fade-alpha", Run = Release030Cases.FadeAlphaFromColor });
            list.Add(new Case { Name = "release030.shown-to-local-and-ended", Run = Release030Cases.ShownToLocalAndEnded });
            list.Add(new Case { Name = "release030.game-orders-and-units", Run = Release030Cases.GameOrdersAndUnits });
            list.Add(new Case { Name = "release030.make-illusion-and-construction", Run = Release030Cases.MakeIllusionAndConstruction });
            list.Add(new Case { Name = "release030.fake-world-move-speed-bounds", Run = Release030Cases.FakeWorldMoveSpeedBounds });
        }

        /// <summary>Adds the unit, hero and ability cases for release/0.31.0.</summary>
        private static void AddRelease031Units(List<Case> list)
        {
            list.Add(new Case { Name = "release031.ability-level-count", Run = Release031UnitCases.LevelCount });
            list.Add(new Case { Name = "release031.unit-bounty", Run = Release031UnitCases.Bounty });
            list.Add(new Case { Name = "release031.unit-live-armor", Run = Release031UnitCases.Armor });
            list.Add(new Case { Name = "release031.unit-defense-type-set", Run = Release031UnitCases.DefenseTypeSet });
            list.Add(new Case { Name = "release031.unit-type-default", Run = Release031UnitCases.TypeDefaultFollowsMorph });
            list.Add(new Case { Name = "release031.hero-learn", Run = Release031UnitCases.HeroLearn });
            list.Add(new Case { Name = "release031.unit-reset-cooldowns", Run = Release031UnitCases.ResetCooldowns });
            list.Add(new Case { Name = "release031.ability-disable", Run = Release031UnitCases.DisableAbility });
            list.Add(new Case { Name = "release031.unit-game-buff-by-id", Run = Release031UnitCases.GameBuffById });
            list.Add(new Case { Name = "release031.unit-game-buff-by-class", Run = Release031UnitCases.GameBuffByClass });
            list.Add(new Case { Name = "release031.unit-research-by-class", Run = Release031UnitCases.ResearchByClass });
            list.Add(new Case { Name = "release031.destructables-in-range", Run = Release031UnitCases.DestructablesInRange });
        }

        /// <summary>Adds the unit, player and ability gap cases for release/0.32.0 (J498, J499, J505).</summary>
        private static void AddRelease032Gaps(List<Case> list)
        {
            list.Add(new Case { Name = "release032.unit-reads", Run = Release032GapCases.UnitReads });
            list.Add(new Case { Name = "release032.unit-serial", Run = Release032GapCases.Serials });
            list.Add(new Case { Name = "release032.weapon-enabled-and-targets", Run = Release032GapCases.WeaponEnabledAndTargets });
            list.Add(new Case { Name = "release032.unit-remove-kind-and-game-buffs", Run = Release032GapCases.RemoveKindAndGameBuffs });
            list.Add(new Case { Name = "release032.unit-under-construction", Run = Release032GapCases.UnderConstruction });
            list.Add(new Case { Name = "release044.first-building-under-construction", Run = Release032GapCases.FirstBuildingUnderConstruction });
            list.Add(new Case { Name = "release032.unit-replace", Run = Release032GapCases.ReplaceUnit });
            list.Add(new Case { Name = "units.replace-hero-state-after-level-up", Run = ReplaceHeroCases.StateAfterLevelUp });
            list.Add(new Case { Name = "orders.by-class-two-spells-each-cast-their-own", Run = ChannelOrderCases.TwoSpellsEachCastTheirOwn });
            list.Add(new Case { Name = "orders.by-class-set-order-is-kept", Run = ChannelOrderCases.SetOrderIsKept });
            list.Add(new Case { Name = "channel-order.same-order-last-added-casts", Run = ChannelOrderCases.SameOrderLastAddedCasts });
            list.Add(new Case { Name = "orders.by-class-without-the-ability", Run = ChannelOrderCases.OrderByClassWithoutTheAbility });
            list.Add(new Case { Name = "channel-hold.locked-runs-to-its-end", Run = ChannelHoldCases.LockedChannelRunsToItsEnd });
            list.Add(new Case { Name = "channel-hold.unlocked-stops", Run = ChannelHoldCases.UnlockedChannelStops });
            list.Add(new Case { Name = "channel-hold.stun-ends-an-unlocked-channel", Run = ChannelHoldCases.StunEndsAnUnlockedChannelOnly });
            list.Add(new Case { Name = "channel-hold.move-ends-an-unlocked-channel", Run = ChannelHoldCases.MoveEndsAnUnlockedChannel });
            list.Add(new Case { Name = "channel-hold.death-and-removal-end-a-channel", Run = ChannelHoldCases.DeathAndRemovalEndAChannel });
            list.Add(new Case { Name = "channel-hold.smart-at-a-place-answers-false", Run = ChannelHoldCases.SmartAtAPlaceAnswersFalse });
            list.Add(new Case { Name = "release032.unit-preload", Run = Release032GapCases.PreloadUnitType });
            list.Add(new Case { Name = "release032.ability-button", Run = Release032GapCases.AbilityButton });
            list.Add(new Case { Name = "release032.player-controller-and-team-number", Run = Release032GapCases.ControllerAndTeamNumber });
            list.Add(new Case { Name = "release032.created-in-area-player-component", Run = Release032GapCases.CreatedInAreaForPlayerComponent });
        }

        /// <summary>Adds the cases for the terrain and pathing packages in a simulation (J223).</summary>
        private static void AddRelease032Pathing(List<Case> list)
        {
            list.Add(new Case { Name = "release032.pathing-open-ground", Run = Release032PathingCases.OpenGround });
            list.Add(new Case { Name = "release032.pathing-wall-and-gap", Run = Release032PathingCases.WallAndGap });
            list.Add(new Case { Name = "release032.pathing-units-in-the-way", Run = Release032PathingCases.UnitsStandInTheWay });
        }

        /// <summary>Adds the cases for the physics package in a simulation (J600).</summary>
        private static void AddSimulatedPhysics(List<Case> list)
        {
            list.Add(new Case { Name = "physics.simulated-body-falls-and-lands", Run = SimulatedPhysicsCases.BodyFallsAndLands });
            list.Add(new Case { Name = "physics.simulated-knockback", Run = SimulatedPhysicsCases.KnockbackMovesTheUnit });
            list.Add(new Case { Name = "physics.simulated-missile-reaches-a-unit", Run = SimulatedPhysicsCases.MissileReachesAUnit });
            list.Add(new Case { Name = "physics.simulated-missile-meets-a-wall", Run = SimulatedPhysicsCases.MissileMeetsAWall });
        }

        /// <summary>Adds the cases for Grid2D and FlowField (J536).</summary>
        private static void AddFlowField(List<Case> list)
        {
            list.Add(new Case { Name = "flowfield.grid-basics", Run = FlowFieldCases.GridBasics });
            list.Add(new Case { Name = "flowfield.open-ground", Run = FlowFieldCases.OpenGround });
            list.Add(new Case { Name = "flowfield.diagonal-corner-rule", Run = FlowFieldCases.DiagonalCornerRule });
            list.Add(new Case { Name = "flowfield.several-goals", Run = FlowFieldCases.SeveralGoals });
            list.Add(new Case { Name = "flowfield.ties-and-same-field", Run = FlowFieldCases.TiesAndSameField });
            list.Add(new Case { Name = "flowfield.waypoints", Run = FlowFieldCases.Waypoints });
            list.Add(new Case { Name = "flowfield.waypoint-cut-off", Run = FlowFieldCases.WaypointCutOff });
            list.Add(new Case { Name = "flowfield.would-block", Run = FlowFieldCases.WouldBlockCases });
            list.Add(new Case { Name = "flowfield.would-block-waypoints", Run = FlowFieldCases.WouldBlockWaypoints });
            list.Add(new Case { Name = "flowfield.from-game-pathing", Run = FlowFieldCases.FromGamePathing });
            list.Add(new Case { Name = "flowfield.creep-and-building", Run = FlowFieldCases.CreepAndBuilding });
            list.Add(new Case { Name = "flowfield.big-serpentine", Run = FlowFieldCases.BigSerpentine });
        }

        /// <summary>Adds the cases for the game cache and W3MMD (J457).</summary>
        private static void AddRelease032Cache(List<Case> list)
        {
            list.Add(new Case { Name = "release032.game-cache", Run = Release032CacheCases.StoreAndRead });
            list.Add(new Case { Name = "release032.game-cache-close", Run = Release032CacheCases.CloseCache });
            list.Add(new Case { Name = "release032.w3mmd-messages", Run = Release032CacheCases.W3MmdMessages });
        }

        /// <summary>Adds the cases for a per-type stat table (J507).</summary>
        private static void AddRelease032StatTable(List<Case> list)
        {
            list.Add(new Case { Name = "release032.stat-set-bases-table", Run = Release032StatTableCases.SetBasesTable });
            list.Add(new Case { Name = "release033.stat-type-bases-follow-morph", Run = Release032StatTableCases.TypeBasesFollowMorph });
        }

        /// <summary>Adds the cases for the core camera pans.</summary>
        private static void AddCameraPans(List<Case> list)
        {
            list.Add(new Case { Name = "camera.pan.player", Run = CameraPanCases.PlayerPans });
        }

        /// <summary>Adds the cases for the unit and player reads: a unit's food, attack numbers, range kind, a mine's gold and CanCast; a player's units, hero limits and Sees.</summary>
        private static void AddUnitPlayerReads(List<Case> list)
        {
            list.Add(new Case { Name = "units.reads", Run = UnitPlayerReadCases.UnitReads });
            list.Add(new Case { Name = "units.attack-kinds", Run = UnitPlayerReadCases.AttackKinds });
            list.Add(new Case { Name = "units.can-cast", Run = UnitPlayerReadCases.CanCast });
            list.Add(new Case { Name = "units.can-target-spells", Run = TargetCases.SpellTargets });
            list.Add(new Case { Name = "units.can-attack", Run = TargetCases.AttackTargets });
            list.Add(new Case { Name = "units.can-attack-second-weapon", Run = TargetCases.SecondWeaponAndGone });
            list.Add(new Case { Name = "units.can-target-levels", Run = TargetCases.AbilityLevelsAndRegistry });
            list.Add(new Case { Name = "units.trains-of", Run = TrainsCases.TrainsOfTypes });
            list.Add(new Case { Name = "units.weapons", Run = WeaponCases.ReadAndSet });
            list.Add(new Case { Name = "units.weapon-range", Run = WeaponCases.RangeSet });
            list.Add(new Case { Name = "units.weapon-damage-stat", Run = WeaponCases.DamageWithStat });
            list.Add(new Case { Name = "units.weapon-range-stat", Run = WeaponCases.RangeWithStat });
            list.Add(new Case { Name = "units.weapon-cooldown", Run = WeaponCases.CooldownAndSpeed });
            list.Add(new Case { Name = "units.weapon-gone", Run = WeaponCases.Gone });
            list.Add(new Case { Name = "players.units", Run = UnitPlayerReadCases.PlayerUnits });
            list.Add(new Case { Name = "players.hero-limits", Run = UnitPlayerReadCases.PlayerHeroLimits });
            list.Add(new Case { Name = "players.sees", Run = UnitPlayerReadCases.PlayerSees });
        }

        /// <summary>Adds the cases of an empty panel or an image catching clicks, an icon slot placed alone and the top bar's dialogs opened from code (J79, J80, J162).</summary>
        private static void AddCatchAndOpen(List<Case> list)
        {
            list.Add(new Case { Name = "frames.panel-catches-clicks", Run = CatchAndOpenCases.PanelCatchesClicks });
            list.Add(new Case { Name = "frames.image-catches-clicks", Run = CatchAndOpenCases.ImageCatchesClicks });
            list.Add(new Case { Name = "kit.icon-slot-alone", Run = CatchAndOpenCases.IconSlotAlone });
            list.Add(new Case { Name = "hud.open-top-bar-dialogs", Run = CatchAndOpenCases.OpenTopBarDialogs });
        }

        /// <summary>Adds the cases for a unit's abilities, the live numbers an ability keeps a base for, attack range as a stat, an owned damage in a simulated swing, the buff marks and the crowd control reduction.</summary>
        private static void AddAbilitiesAndControl(List<Case> list)
        {
            list.Add(new Case { Name = "abilities.list", Run = AbilityControlCases.AbilitiesList });
            list.Add(new Case { Name = "abilities.notice", Run = AbilityControlCases.AbilitiesNotice });
            list.Add(new Case { Name = "abilities.live-numbers-keep-a-base", Run = AbilityControlCases.LiveNumbersKeepABase });
            list.Add(new Case { Name = "abilities.live-numbers-need-the-ability", Run = AbilityControlCases.LiveNumbersNeedTheAbility });
            list.Add(new Case { Name = "stats.attack-range", Run = AbilityControlCases.AttackRange });
            list.Add(new Case { Name = "stats.attack-range-owned", Run = AbilityControlCases.AttackRangeOwned });
            list.Add(new Case { Name = "simulation.attack-range-stat", Run = AbilityControlCases.SimulationAttackRange });
            list.Add(new Case { Name = "simulation.owned-damage", Run = AbilityControlCases.SimulationOwnedDamage });
            list.Add(new Case { Name = "buffs.marks", Run = AbilityControlCases.BuffMarks });
            list.Add(new Case { Name = "kit.buff-row-harmful", Run = AbilityControlCases.BuffRowHarmful });
            list.Add(new Case { Name = "buffs.crowd-control-own", Run = AbilityControlCases.CrowdControlOwnBuff });
            list.Add(new Case { Name = "buffs.crowd-control-strongest", Run = AbilityControlCases.CrowdControlStrongest });
            list.Add(new Case { Name = "spellbuff.crowd-control-game-buff", Run = AbilityControlCases.CrowdControlGameBuff });
        }

        /// <summary>Adds the cases for the AI combat package: meeting, target choice, casting, pulling back, the leash and the lane walker.</summary>
        private static void AddCombat(List<Case> list)
        {
            list.Add(new Case { Name = "ai.combat.targets", Run = CombatCases.Targets });
            list.Add(new Case { Name = "ai.combat.ruled-out", Run = CombatCases.RuledOut });
            list.Add(new Case { Name = "ai.combat.weights", Run = CombatCases.Weights });
            list.Add(new Case { Name = "hold.stuns", Run = UnitHoldCases.Stuns });
            list.Add(new Case { Name = "hold.walkers", Run = UnitHoldCases.Walkers });
            list.Add(new Case { Name = "hold.holds", Run = UnitHoldCases.Holds });
            list.Add(new Case { Name = "hold.end-with-the-unit", Run = UnitHoldCases.HoldsEndWithTheUnit });
            list.Add(new Case { Name = "hold.brains-wait", Run = UnitHoldCases.BrainsWait });
            list.Add(new Case { Name = "ai.combat.fighter-conditions", Run = CombatCases.FighterConditions });
            list.Add(new Case { Name = "ai.combat.spells", Run = CombatCases.Spells });
            list.Add(new Case { Name = "ai.combat.cast-ends", Run = CombatCases.CastEnds });
            list.Add(new Case { Name = "ai.combat.refused", Run = CombatCases.Refused });
            list.Add(new Case { Name = "ai.combat.pull-back", Run = CombatCases.PullingBack });
            list.Add(new Case { Name = "ai.combat.take-up-by-stretch", Run = CombatCases.TakeUpByStretch });
            list.Add(new Case { Name = "ai.combat.leash", Run = CombatCases.Leash });
            list.Add(new Case { Name = "ai.combat.set-aside", Run = CombatCases.SetAside });
            list.Add(new Case { Name = "ai.combat.after-a-kill", Run = CombatCases.AfterAKill });
            list.Add(new Case { Name = "ai.combat.attacker", Run = CombatCases.Attacker });
            list.Add(new Case { Name = "ai.combat.unseen", Run = CombatCases.Unseen });
            list.Add(new Case { Name = "ai.combat.meet-range", Run = CombatCases.MeetRange });
            list.Add(new Case { Name = "ai.combat.lane-walker", Run = CombatCases.LaneWalkerSettings });
            list.Add(new Case { Name = "ai.combat.squad", Run = CombatCases.Squads });
            list.Add(new Case { Name = "ai.combat.attack-march-walks", Run = AttackMarchCases.AttackMarchWalks });
            list.Add(new Case { Name = "ai.combat.attack-march-takes-up-ahead", Run = AttackMarchCases.AttackMarchTakesUpAhead });
            list.Add(new Case { Name = "ai.combat.attack-march-leaves-fighting-to-the-game", Run = AttackMarchCases.AttackMarchLeavesFightingToTheGame });
            list.Add(new Case { Name = "ai.combat.idle-resend-sends-on", Run = AttackMarchCases.IdleResendSendsOn });
            list.Add(new Case { Name = "ai.combat.idle-resend-batches", Run = AttackMarchCases.IdleResendBatches });
            list.Add(new Case { Name = "ai.combat.idle-resend-no-limit", Run = AttackMarchCases.IdleResendNoLimit });
            list.Add(new Case { Name = "ai.combat.idle-resend-throttles", Run = AttackMarchCases.IdleResendThrottles });
            list.Add(new Case { Name = "ai.combat.idle-resend-forgets", Run = AttackMarchCases.IdleResendForgets });
        }

        /// <summary>Adds the cases for the fast simulation: its steps, the hold, walking, fighting, acquiring, seeds, the read-outs, the order names and casts.</summary>
        private static void AddSimulation(List<Case> list)
        {
            list.Add(new Case { Name = "simulation.steps", Run = SimulationCases.StepsInOrder });
            list.Add(new Case { Name = "simulation.hold", Run = SimulationCases.Hold });
            list.Add(new Case { Name = "simulation.seeded", Run = SimulationCases.Seeded });
            list.Add(new Case { Name = "simulation.walk", Run = SimulationCases.Walk });
            list.Add(new Case { Name = "simulation.queue-runs", Run = SimulationCases.QueueRuns });
            list.Add(new Case { Name = "simulation.queue-clears", Run = SimulationCases.QueueClears });
            list.Add(new Case { Name = "simulation.queue-refused", Run = SimulationCases.QueueRefused });
            list.Add(new Case { Name = "simulation.order-refused-paused", Run = SimulationCases.OrderRefusedPaused });
            list.Add(new Case { Name = "simulation.order-refused-dead", Run = SimulationCases.OrderRefusedDead });
            list.Add(new Case { Name = "simulation.order-to-stunned-unit", Run = SimulationCases.OrderToStunnedUnit });
            list.Add(new Case { Name = "simulation.last-order-kept", Run = SimulationCases.LastOrderKept });
            list.Add(new Case { Name = "simulation.duel", Run = SimulationCases.Duel });
            list.Add(new Case { Name = "simulation.armor", Run = SimulationCases.Armor });
            list.Add(new Case { Name = "simulation.seed", Run = SimulationCases.Seed });
            list.Add(new Case { Name = "simulation.acquire", Run = SimulationCases.Acquire });
            list.Add(new Case { Name = "simulation.attack-move", Run = SimulationCases.AttackMove });
            list.Add(new Case { Name = "simulation.hold-position", Run = SimulationCases.HoldPosition });
            list.Add(new Case { Name = "simulation.stop", Run = SimulationCases.Stop });
            list.Add(new Case { Name = "simulation.alive", Run = SimulationCases.Alive });
            list.Add(new Case { Name = "simulation.map-start", Run = SimulationCases.MapStart });
            list.Add(new Case { Name = "simulation.map-components", Run = SimulationCases.MapComponents });
            list.Add(new Case { Name = "simulation.brain-order-is-kept", Run = SimulationCases.BrainOrderIsKept });
            list.Add(new Case { Name = "simulation.find", Run = SimulationCases.FindsUnits });
            list.Add(new Case { Name = "simulation.interact", Run = SimulationCases.Interacts });
            list.Add(new Case { Name = "simulation.smart", Run = SimulationCases.Smart });
            list.Add(new Case { Name = "simulation.removed-target", Run = SimulationCases.RemovedTarget });
            list.Add(new Case { Name = "simulation.reaction-order", Run = SimulationCases.ReactionOrder });
            list.Add(new Case { Name = "simulation.many-attackers", Run = SimulationCases.ManyAttackers });
            list.Add(new Case { Name = "simulation.map-draws", Run = SimulationCases.MapDraws });
            list.Add(new Case { Name = "simulation.spell-ends", Run = SimulationCases.SpellEnds });
            list.Add(new Case { Name = "simulation.order-names", Run = SimulationCases.OrderNames });
            list.Add(new Case { Name = "simulation.cast", Run = SimulationCases.Cast });
            list.Add(new Case { Name = "simulation.cast-refused", Run = SimulationCases.CastRefused });
            list.Add(new Case { Name = "simulation.cast-events", Run = SimulationCases.CastEvents });
            list.Add(new Case { Name = "simulation.cast-events-refused-and-off", Run = SimulationCases.CastEventsRefusedAndOff });
            list.Add(new Case { Name = "simulation.people", Run = SimulationPlayersCases.People });
            list.Add(new Case { Name = "simulation.options-refused", Run = SimulationPlayersCases.OptionsRefused });
            list.Add(new Case { Name = "simulation.own-slots", Run = SimulationPlayersCases.OwnSlots });
            list.Add(new Case { Name = "simulation.person-files", Run = SimulationPlayersCases.Files });
            list.Add(new Case { Name = "simulation.file-written", Run = SimulationPlayersCases.FileWritten });
            list.Add(new Case { Name = "simulation.leave", Run = SimulationPlayersCases.Leave });
            list.Add(new Case { Name = "simulation.errors-kept", Run = SimulationPlayersCases.ErrorsKept });
            list.Add(new Case { Name = "simulation.fail-on-error", Run = SimulationPlayersCases.FailOnError });
            list.Add(new Case { Name = "simulation.destructable-target", Run = SimulationPlayersCases.DestructableTarget });
            list.Add(new Case { Name = "simulation.ground-tiles-and-blight", Run = SimulationPlayersCases.GroundTilesAndBlight });
            list.Add(new Case { Name = "simulation.ground-clear-and-open-ground", Run = SimulationPlayersCases.GroundClearAndOpenGround });
            list.Add(new Case { Name = "simulation.round-blight-is-a-square-of-tiles", Run = SimulationPlayersCases.RoundBlightIsASquareOfTiles });
            list.Add(new Case { Name = "simulation.empty-slots-keep-their-controller", Run = SimulationPlayersCases.EmptySlotsKeepTheirController });
            list.Add(new Case { Name = "simulation.run-adds-up", Run = SimulationExactCases.RunAddsUp });
            list.Add(new Case { Name = "simulation.run-until-asks-for-what-it-plays", Run = SimulationExactCases.RunUntilAsksForWhatItPlays });
            list.Add(new Case { Name = "simulation.select-raises-reactions", Run = SimulationExactCases.SelectRaisesReactions });
            list.Add(new Case { Name = "simulation.replaced-refuses", Run = SimulationExactCases.ReplacedSimulationRefuses });
            list.Add(new Case { Name = "simulation.unlisted-slots", Run = SimulationGapsCases.UnlistedSlots });
            list.Add(new Case { Name = "simulation.no-slots-listed", Run = SimulationGapsCases.NoSlotsListed });
            list.Add(new Case { Name = "simulation.chat-from-no-one", Run = SimulationGapsCases.ChatFromNoOne });
            list.Add(new Case { Name = "simulation.area-enter-leave", Run = SimulationGapsCases.AreaEnterAndLeave });
            list.Add(new Case { Name = "simulation.area-moved-by-code", Run = SimulationGapsCases.AreaMovedByCode });
            list.Add(new Case { Name = "simulation.area-unit-made-inside", Run = SimulationGapsCases.AreaUnitMadeInside });
            list.Add(new Case { Name = "simulation.area-unit-removed", Run = SimulationGapsCases.AreaUnitRemoved });
            list.Add(new Case { Name = "simulation.area-unit-dies", Run = SimulationGapsCases.AreaUnitDies });
            list.Add(new Case { Name = "simulation.no-dummy", Run = SimulationCases.NoDummy });
            list.Add(new Case { Name = "simulation.replan", Run = SimulationCases.Replan });
            list.Add(new Case { Name = "simulation.hits.halving", Run = SimulationHitCases.HalvingChangesTheFight });
            list.Add(new Case { Name = "simulation.hits.miss", Run = SimulationHitCases.MissedSwings });
            list.Add(new Case { Name = "simulation.hits.heal", Run = SimulationHitCases.HealDuringAFight });
            list.Add(new Case { Name = "simulation.hits.spare", Run = SimulationHitCases.SpareInTheLethalStage });
            list.Add(new Case { Name = "simulation.hits.seed", Run = SimulationHitCases.SameSeedSameRun });
            list.Add(new Case { Name = "simulation.hits.code", Run = SimulationHitCases.CodeHitsGoThroughTheStages });
            list.Add(new Case { Name = "simulation.hits.damage-modifier", Run = SimulationHitCases.DamageModifierShortensTheFight });
            list.Add(new Case { Name = "simulation.hits.attack-speed", Run = SimulationHitCases.AttackSpeedRaisesTheSwings });
            list.Add(new Case { Name = "simulation.hits.quiet-map", Run = SimulationHitCases.QuietMapPlaysAsBefore });
            list.Add(new Case { Name = "simulation.walk-follows-speed-change", Run = SimulationReportedCases.WalkFollowsSpeedChange });
            list.Add(new Case { Name = "simulation.hidden-do-not-fight", Run = SimulationReportedCases.HiddenUnitsDoNotFight });
            list.Add(new Case { Name = "simulation.loaded-do-not-fight", Run = SimulationReportedCases.LoadedUnitsDoNotFight });
            list.Add(new Case { Name = "simulation.attack-on-hidden-ends", Run = SimulationReportedCases.AttackOnAHiddenUnitWalksUpAndEnds });
            list.Add(new Case { Name = "simulation.shown-again-fights", Run = SimulationReportedCases.ShownAgainFights });
            list.Add(new Case { Name = "simulation.acquired-attack-ends-at-alliance", Run = SimulationReportedCases.AcquiredAttackEndsAtAlliance });
            list.Add(new Case { Name = "simulation.ordered-attack-goes-on-at-alliance", Run = SimulationReportedCases.OrderedAttackGoesOnAtAlliance });
            list.Add(new Case { Name = "simulation.units-in-world-lists-created", Run = SimulationReportedCases.UnitsInWorldListsCreatedUnits });
            list.Add(new Case { Name = "simulation.invulnerable-takes-no-damage-from-code", Run = SimulationReportedCases.InvulnerableTakesNoDamageFromCode });
            list.Add(new Case { Name = "simulation.destructables-in-world-lists-created", Run = SimulationReportedCases.DestructablesInWorldListsCreatedOnes });
            list.Add(new Case { Name = "simulation.items-in-world-lists-created", Run = SimulationReportedCases.ItemsInWorldListsCreatedOnes });
            list.Add(new Case { Name = "simulation.hide-mid-fight.melee-control", Run = SimulationHideFightCases.MeleeControl });
            list.Add(new Case { Name = "simulation.hide-mid-fight.ranged-control", Run = SimulationHideFightCases.RangedControl });
            list.Add(new Case { Name = "simulation.hide-mid-fight.melee-before-landing", Run = SimulationHideFightCases.HideBeforeTheSwingLands });
            list.Add(new Case { Name = "simulation.hide-mid-fight.arrow-in-the-air", Run = SimulationHideFightCases.HideWithTheArrowInTheAir });
            list.Add(new Case { Name = "simulation.hide-mid-fight.load-before-landing", Run = SimulationHideFightCases.LoadBeforeTheSwingLands });
            list.Add(new Case { Name = "simulation.hide-mid-fight.ordered-melee", Run = SimulationHideFightCases.HideWithAnOrderedAttack });
            list.Add(new Case { Name = "simulation.hide-mid-fight.ordered-arrow", Run = SimulationHideFightCases.HideWithAnOrderedShot });
            list.Add(new Case { Name = "simulation.hide-mid-fight.backswing", Run = SimulationHideFightCases.HideInTheBackswing });
            list.Add(new Case { Name = "simulation.hide-mid-fight.unload-fights-again", Run = SimulationHideFightCases.UnloadedUnitFightsAgain });
            list.Add(new Case { Name = "simulation.hide-mid-fight.shown-fights-within-acquisition-range", Run = SimulationHideFightCases.ShownAgainFightsOnlyWithinAcquisitionRange });
        }

        /// <summary>Adds the cases for the AI package: brains, their loop, facts and blackboards, brain orders, full control, and utility AI.</summary>
        private static void AddAttackTiming(List<Case> list)
        {
            list.Add(new Case { Name = "simulation.attack-timing.melee-hit-after-the-damage-point", Run = SimulationAttackTimingCases.MeleeHitLandsADamagePointAfterTheSwing });
            list.Add(new Case { Name = "simulation.attack-timing.arrow-lands-after-the-flight", Run = SimulationAttackTimingCases.ArrowLandsAfterTheFlight });
            list.Add(new Case { Name = "simulation.attack-timing.arrow-close-lands-at-once-far-flies", Run = SimulationAttackTimingCases.ArrowFromCloseLandsAtOnceAndFromFarFlies });
            list.Add(new Case { Name = "simulation.attack-timing.instant-weapon-no-flight", Run = SimulationAttackTimingCases.InstantWeaponHasNoFlight });
            list.Add(new Case { Name = "simulation.attack-timing.arrow-follows-a-walking-target", Run = SimulationAttackTimingCases.ArrowFollowsATargetThatWalksAway });
            list.Add(new Case { Name = "simulation.attack-timing.swing-on-a-target-moved-away", Run = SimulationAttackTimingCases.SwingFollowsATargetMovedAwayToAPoint });
            list.Add(new Case { Name = "simulation.attack-timing.melee-reach-range-buffer-radii", Run = SimulationAttackTimingCases.MeleeReachIsRangePlusBufferPlusBothRadii });
            list.Add(new Case { Name = "simulation.attack-timing.arrow-not-loosed-at-a-far-target", Run = SimulationAttackTimingCases.ArrowNotLoosedAtATargetMovedFarAway });
            list.Add(new Case { Name = "simulation.attack-timing.target-killed-before-the-hit", Run = SimulationAttackTimingCases.TargetKilledBeforeTheHitTakesNone });
            list.Add(new Case { Name = "simulation.attack-timing.target-killed-in-flight", Run = SimulationAttackTimingCases.TargetKilledInFlightTakesNoArrow });
            list.Add(new Case { Name = "simulation.attack-timing.invulnerable-before-the-hit", Run = SimulationAttackTimingCases.InvulnerableTargetIsLetAloneBeforeTheHit });
            list.Add(new Case { Name = "simulation.attack-timing.invulnerable-in-flight", Run = SimulationAttackTimingCases.InvulnerableInFlightTheArrowLandsForNothing });
            list.Add(new Case { Name = "simulation.attack-timing.invulnerable-in-flight-damaging-reads-roll", Run = SimulationAttackTimingCases.InvulnerableInFlightTheDamagingEventReadsTheRoll });
            list.Add(new Case { Name = "simulation.attack-timing.invulnerable-code-hit-whatever-set", Run = SimulationAttackTimingCases.InvulnerableCodeHitTakesNothingWhateverTheReactionsSet });
            list.Add(new Case { Name = "simulation.attack-timing.hidden-target-takes-no-hit", Run = SimulationAttackTimingCases.HiddenTargetTakesNoSwingNorArrow });
            list.Add(new Case { Name = "simulation.attack-timing.stopped-before-the-hit", Run = SimulationAttackTimingCases.StoppedBeforeTheHitDealsNoneAndKeepsTheCooldown });
            list.Add(new Case { Name = "simulation.attack-timing.archer-moved-or-stopped-before-launch", Run = SimulationAttackTimingCases.ArcherMovedOrStoppedBeforeTheLaunchDealsNone });
            list.Add(new Case { Name = "simulation.attack-timing.paused-before-the-hit", Run = SimulationAttackTimingCases.PausedBeforeTheHitDealsNoneAndSwingsAgainWhenFreed });
            list.Add(new Case { Name = "simulation.attack-timing.stun-during-the-swing", Run = SimulationAttackTimingCases.StunDuringTheSwingDropsItAndSwingsAgainATenthAfter });
            list.Add(new Case { Name = "simulation.attack-timing.stunned-idle-unit-does-nothing", Run = SimulationAttackTimingCases.StunnedIdleUnitDoesNotAcquireOrWalk });
            list.Add(new Case { Name = "simulation.attack-timing.attacker-killed-or-removed-before-the-hit", Run = SimulationAttackTimingCases.AttackerKilledOrRemovedBeforeTheHitDealsNone });
            list.Add(new Case { Name = "simulation.attack-timing.hidden-attacker-swing-lands", Run = SimulationAttackTimingCases.HiddenAttackerSwingLands });
            list.Add(new Case { Name = "simulation.attack-timing.arrow-lands-whatever-the-archer-does", Run = SimulationAttackTimingCases.ArrowInTheAirLandsWhateverTheArcherDoes });
            list.Add(new Case { Name = "simulation.attack-timing.dead-archers-arrow-keeps-its-credit", Run = SimulationAttackTimingCases.ArrowOfADeadArcherKeepsItsCredit });
            list.Add(new Case { Name = "simulation.attack-timing.kill-credit", Run = SimulationAttackTimingCases.HitThatKillsGivesTheAttackerTheKill });
            list.Add(new Case { Name = "simulation.attack-timing.attack-speed-divides-the-damage-point", Run = SimulationAttackTimingCases.AttackSpeedDividesTheDamagePoint });
        }

        private static void AddAI(List<Case> list)
        {
            list.Add(new Case { Name = "ai.brains.think-on-each-actor", Run = BrainCases.ThinkOnEachActor });
            list.Add(new Case { Name = "ai.brains.ticks", Run = BrainCases.Ticks });
            list.Add(new Case { Name = "ai.brains.spread", Run = BrainCases.Spread });
            list.Add(new Case { Name = "ai.brains.spread-at-a-steady-rate", Run = BrainCases.SpreadAtASteadyRate });
            list.Add(new Case { Name = "ai.brains.woken-by-another", Run = BrainCases.WokenByAnother });
            list.Add(new Case { Name = "ai.brains.ticks-leave-their-step", Run = BrainCases.TicksLeaveTheirStep });
            list.Add(new Case { Name = "ai.brains.wake-once", Run = BrainCases.WakeOnce });
            list.Add(new Case { Name = "ai.brains.throwing-think", Run = BrainCases.ThrowingThink });
            list.Add(new Case { Name = "ai.brains.due-order", Run = BrainCases.DueOrder });
            list.Add(new Case { Name = "ai.facts.written", Run = FactCases.Written });
            list.Add(new Case { Name = "ai.facts.worked-out", Run = FactCases.WorkedOut });
            list.Add(new Case { Name = "ai.facts.owner-change", Run = FactCases.OwnerChange });
            list.Add(new Case { Name = "ai.facts.from-an-early-file", Run = FactCases.FromAnEarlyFile });
            list.Add(new Case { Name = "ai.orders.point", Run = BrainOrderCases.PointOrders });
            list.Add(new Case { Name = "ai.orders.target-and-plain", Run = BrainOrderCases.TargetAndPlainOrders });
            list.Add(new Case { Name = "ai.orders.idle-just-after", Run = BrainOrderCases.IdleJustAfter });
            list.Add(new Case { Name = "ai.orders.second-try", Run = BrainOrderCases.SecondTry });
            list.Add(new Case { Name = "ai.orders.held-while-boarding", Run = BrainOrderCases.HeldWhileBoarding });
            list.Add(new Case { Name = "ai.build.unit-calls", Run = BuilderCases.UnitCalls });
            list.Add(new Case { Name = "ai.build.cancel-call", Run = BuilderCases.CancelCall });
            list.Add(new Case { Name = "ai.build.brain-build", Run = BuilderCases.BrainBuild });
            list.Add(new Case { Name = "ai.build.refused-keeps-site", Run = BuilderCases.RefusedKeepsSite });
            list.Add(new Case { Name = "ai.build.sent-back", Run = BuilderCases.SentBack });
            list.Add(new Case { Name = "ai.build.whose-building", Run = BuilderCases.WhoseBuilding });
            list.Add(new Case { Name = "ai.build.brain-train", Run = BuilderCases.BrainTrain });
            list.Add(new Case { Name = "ai.build.full-control", Run = BuilderCases.FullControl });
            list.Add(new Case { Name = "ai.build.refused-keeps-mark", Run = BuilderCases.RefusedKeepsMark });
            list.Add(new Case { Name = "ai.build.queued-in-front", Run = BuilderCases.QueuedInFront });
            list.Add(new Case { Name = "ai.build.node", Run = BuilderCases.Node });
            list.Add(new Case { Name = "ai.build.node-fails", Run = BuilderCases.NodeFails });
            list.Add(new Case { Name = "ai.full-control.acquire", Run = FullControlCases.Acquire });
            list.Add(new Case { Name = "ai.full-control.foreign-order", Run = FullControlCases.ForeignOrder });
            list.Add(new Case { Name = "ai.full-control.one-answer", Run = FullControlCases.OneAnswer });
            list.Add(new Case { Name = "ai.full-control.code-orders", Run = FullControlCases.CodeOrders });
            list.Add(new Case { Name = "ai.full-control.sleep", Run = FullControlCases.Sleep });
            list.Add(new Case { Name = "ai.full-control.give-back", Run = FullControlCases.GiveBack });
            list.Add(new Case { Name = "ai.full-control.not-stuck-on-hold", Run = FullControlCases.NotStuckOnHold });
            list.Add(new Case { Name = "ai.full-control.code-calls", Run = FullControlCases.CodeCalls });
            list.Add(new Case { Name = "ai.full-control.code-hold", Run = FullControlCases.CodeHold });
            list.Add(new Case { Name = "ai.full-control.refused", Run = FullControlCases.Refused });
            list.Add(new Case { Name = "ai.full-control.game-load", Run = FullControlCases.GameLoad });
            list.Add(new Case { Name = "ai.full-control.two-brains", Run = FullControlCases.TwoBrains });
            list.Add(new Case { Name = "ai.full-control.set-early", Run = FullControlCases.SetEarly });
            list.Add(new Case { Name = "ai.full-control.in-play", Run = FullControlCases.InPlay });
            list.Add(new Case { Name = "ai.full-control.lean-on-in-play", Run = FullControlCases.LeanOnInPlay });
            list.Add(new Case { Name = "ai.full-control.queued-comes-back", Run = FullControlCases.QueuedComesBack });
            list.Add(new Case { Name = "ai.full-control.refused-queued-attack", Run = FullControlCases.RefusedQueuedAttack });
            list.Add(new Case { Name = "ai.full-control.queued-smart", Run = FullControlCases.QueuedSmart });
            list.Add(new Case { Name = "ai.full-control.queued-stack", Run = FullControlCases.QueuedStack });
            list.Add(new Case { Name = "ai.utility.curves", Run = UtilityCases.Curves });
            list.Add(new Case { Name = "ai.utility.points", Run = UtilityCases.Points });
            list.Add(new Case { Name = "ai.utility.scores", Run = UtilityCases.Scores });
            list.Add(new Case { Name = "ai.utility.ranges", Run = UtilityCases.Ranges });
            list.Add(new Case { Name = "ai.utility.chain", Run = UtilityCases.Chain });
            list.Add(new Case { Name = "ai.utility.ruled-out", Run = UtilityCases.RuledOut });
            list.Add(new Case { Name = "ai.utility.pick", Run = UtilityCases.Pick });
            list.Add(new Case { Name = "ai.utility.keep", Run = UtilityCases.Keep });
            list.Add(new Case { Name = "ai.utility.run", Run = UtilityCases.Run });
            list.Add(new Case { Name = "ai.utility.in-a-brain", Run = UtilityCases.InABrain });
            list.Add(new Case { Name = "ai.utility.list-scores", Run = ListChoiceCases.Scores });
            list.Add(new Case { Name = "ai.utility.list-pick", Run = ListChoiceCases.Pick });
            list.Add(new Case { Name = "ai.utility.list-in-a-brain", Run = ListChoiceCases.InABrain });
            list.Add(new Case { Name = "ai.simulation.brains-win", Run = SimulationBrainCases.BrainsWin });
        }

        /// <summary>Adds the cases for the AI package's behaviour trees: each node, the watching of When, and the tree's Run and Stop.</summary>
        private static void AddAITrees(List<Case> list)
        {
            list.Add(new Case { Name = "ai.trees.sequence", Run = BehaviourTreeCases.Sequence });
            list.Add(new Case { Name = "ai.trees.select", Run = BehaviourTreeCases.Select });
            list.Add(new Case { Name = "ai.trees.when-cuts-in", Run = BehaviourTreeCases.WhenCutsIn });
            list.Add(new Case { Name = "ai.trees.when-ends-its-branch", Run = BehaviourTreeCases.WhenEndsItsBranch });
            list.Add(new Case { Name = "ai.trees.when-failing-at-once", Run = BehaviourTreeCases.WhenFailingAtOnce });
            list.Add(new Case { Name = "ai.trees.only-a-select-watches", Run = BehaviourTreeCases.OnlyASelectWatches });
            list.Add(new Case { Name = "ai.trees.parallel", Run = BehaviourTreeCases.Parallel });
            list.Add(new Case { Name = "ai.trees.repeat", Run = BehaviourTreeCases.Repeat });
            list.Add(new Case { Name = "ai.trees.invert-and-succeed", Run = BehaviourTreeCases.InvertAndSucceed });
            list.Add(new Case { Name = "ai.trees.facts", Run = BehaviourTreeCases.Facts });
            list.Add(new Case { Name = "ai.trees.wait", Run = BehaviourTreeCases.Wait });
            list.Add(new Case { Name = "ai.trees.cooldown", Run = BehaviourTreeCases.Cooldown });
            list.Add(new Case { Name = "ai.trees.timeout", Run = BehaviourTreeCases.Timeout });
            list.Add(new Case { Name = "ai.trees.pick", Run = BehaviourTreeCases.Pick });
            list.Add(new Case { Name = "ai.trees.one-tree-per-node", Run = BehaviourTreeCases.OneTreePerNode });
            list.Add(new Case { Name = "ai.trees.nested-run", Run = BehaviourTreeCases.NestedRun });
            list.Add(new Case { Name = "ai.trees.stop", Run = BehaviourTreeCases.Stop });
            list.Add(new Case { Name = "ai.trees.stop-during-run", Run = BehaviourTreeCases.StopDuringRun });
            list.Add(new Case { Name = "ai.trees.names-apart", Run = BehaviourTreeCases.NamesApart });
            list.Add(new Case { Name = "ai.trees.unit-brain", Run = BehaviourTreeCases.UnitBrainTree });
            list.Add(new Case { Name = "ai.trees.move-to", Run = TreeUnitCases.MoveTo });
            list.Add(new Case { Name = "ai.trees.attack", Run = TreeUnitCases.Attack });
            list.Add(new Case { Name = "ai.trees.cast", Run = TreeUnitCases.Cast });
            list.Add(new Case { Name = "ai.trees.cast-typed", Run = TreeUnitCases.CastTyped });
            list.Add(new Case { Name = "ai.trees.follow-route", Run = TreeUnitCases.FollowRoute });
            list.Add(new Case { Name = "ai.trees.nearest-stretch", Run = TreeUnitCases.NearestStretch });
            list.Add(new Case { Name = "ai.trees.use-item", Run = TreeUnitCases.UseItem });
        }

        /// <summary>Adds the cases for the AI package's tools (K7): the brain view, the decision log and the commands; they exist only in a development build, as the debug mode does.</summary>
        private static void AddAITools(List<Case> list)
        {
            // Named debug.*, as the debug mode's cases are: the release Lua test leaves those out of its count by that prefix.
#if DEBUG
            list.Add(new Case { Name = "debug.ai-tools.view-tree", Run = BrainToolsCases.ViewTree });
            list.Add(new Case { Name = "debug.ai-tools.view-choice", Run = BrainToolsCases.ViewChoice });
            list.Add(new Case { Name = "debug.ai-tools.view-facts", Run = BrainToolsCases.ViewFacts });
            list.Add(new Case { Name = "debug.ai-tools.view-other-actors", Run = BrainToolsCases.ViewOtherActors });
            list.Add(new Case { Name = "debug.ai-tools.view-folds", Run = BrainToolsCases.ViewFolds });
            list.Add(new Case { Name = "debug.ai-tools.brain-selects", Run = BrainToolsCases.BrainSelects });
            list.Add(new Case { Name = "debug.ai-tools.log-choice", Run = BrainToolsCases.LogChoice });
            list.Add(new Case { Name = "debug.ai-tools.log-tree", Run = BrainToolsCases.LogTree });
            list.Add(new Case { Name = "debug.ai-tools.log-class", Run = BrainToolsCases.LogClass });
            list.Add(new Case { Name = "debug.ai-tools.log-keeps-newest", Run = BrainToolsCases.LogKeepsNewest });
            list.Add(new Case { Name = "debug.ai-tools.force", Run = BrainToolsCases.Force });
            list.Add(new Case { Name = "debug.ai-tools.fact", Run = BrainToolsCases.SetFact });
            list.Add(new Case { Name = "debug.ai-tools.fact-up-the-chain", Run = BrainToolsCases.FactUpTheChain });
            list.Add(new Case { Name = "debug.ai-tools.log-written", Run = BrainToolsCases.LogWritten });
            list.Add(new Case { Name = "debug.ai-tools.view-list-choice", Run = BrainToolsCases.ViewListChoice });
            list.Add(new Case { Name = "debug.ai-tools.wake", Run = BrainToolsCases.Wake });
            list.Add(new Case { Name = "debug.ai-tools.off-and-map-commands", Run = BrainToolsCases.OffAndMapCommands });
            list.Add(new Case { Name = "debug.ai-tools.enum-and-nullable-facts", Run = BrainToolsCases.EnumAndNullableFacts });
            list.Add(new Case { Name = "debug.ai-tools.before-any-brain", Run = BrainToolsCases.BeforeAnyBrain });
            list.Add(new Case { Name = "debug.ai-tools.force-pick", Run = BrainToolsCases.ForcePick });
            list.Add(new Case { Name = "debug.ai-tools.log-two-brains", Run = BrainToolsCases.LogTwoBrains });
            list.Add(new Case { Name = "debug.ai-tools.negative-fact", Run = BrainToolsCases.NegativeFact });
            list.Add(new Case { Name = "debug.ai-tools.ending-while-logged-and-forced", Run = BrainToolsCases.EndingWhileLoggedAndForced });
#endif
        }

        /// <summary>Adds the cases for the procgen package: noise, fields and the terrain generator.</summary>
        private static void AddProcgen(List<Case> list)
        {
            list.Add(new Case { Name = "procgen.noise.hash", Run = NoiseCases.Hash });
            list.Add(new Case { Name = "procgen.noise.smooth", Run = NoiseCases.Smooth });
            list.Add(new Case { Name = "procgen.noise.layered", Run = NoiseCases.Layered });
            list.Add(new Case { Name = "procgen.field.basics", Run = NoiseCases.FieldBasics });
            list.Add(new Case { Name = "procgen.field.shaping", Run = NoiseCases.FieldShaping });
            list.Add(new Case { Name = "procgen.terrain.same-seed", Run = TerrainGeneratorCases.SameSeed });
            list.Add(new Case { Name = "procgen.terrain.seams", Run = TerrainGeneratorCases.Seams });
            list.Add(new Case { Name = "procgen.terrain.quarters", Run = TerrainGeneratorCases.Quarters });
            list.Add(new Case { Name = "procgen.terrain.range-and-fade", Run = TerrainGeneratorCases.RangeAndFade });
            list.Add(new Case { Name = "procgen.terrain.paint", Run = TerrainGeneratorCases.Paint });
            list.Add(new Case { Name = "procgen.terrain.block-and-level", Run = TerrainGeneratorCases.BlockAndLevel });
            list.Add(new Case { Name = "procgen.terrain.apply", Run = TerrainGeneratorCases.Apply });
            list.Add(new Case { Name = "procgen.terrain.make-in-steps", Run = TerrainGeneratorCases.MakeInSteps });
            list.Add(new Case { Name = "procgen.terrain.make-stopped", Run = TerrainGeneratorCases.MakeStopped });
            list.Add(new Case { Name = "procgen.wide.plan", Run = WideCraterCases.Plan });
            list.Add(new Case { Name = "procgen.wide.make", Run = WideCraterCases.Make });
            list.Add(new Case { Name = "procgen.wide.flat-skips-heights", Run = WideCraterCases.FlatSkipsHeights });
            list.Add(new Case { Name = "procgen.wide.apply", Run = WideCraterCases.Apply });
            list.Add(new Case { Name = "procgen.wide.paced", Run = WideCraterCases.Paced });
            list.Add(new Case { Name = "procgen.wide.slow-reported", Run = WideCraterCases.SlowReported });
            list.Add(new Case { Name = "procgen.terrain.refused", Run = TerrainGeneratorCases.Refused });
            list.Add(new Case { Name = "procgen.trees.rules", Run = TerrainGeneratorCases.TreeRules });
            list.Add(new Case { Name = "procgen.trees.seams", Run = TerrainGeneratorCases.TreeSeams });
            list.Add(new Case { Name = "procgen.trees.everywhere", Run = TerrainGeneratorCases.TreesEverywhere });
            list.Add(new Case { Name = "procgen.trees.make", Run = TerrainGeneratorCases.MakeTrees });
            list.Add(new Case { Name = "procgen.places.picked", Run = PlacesAndRoadsCases.Picked });
            list.Add(new Case { Name = "procgen.places.levelled", Run = PlacesAndRoadsCases.Levelled });
            list.Add(new Case { Name = "procgen.places.made", Run = PlacesAndRoadsCases.Made });
            list.Add(new Case { Name = "procgen.places.rectangle", Run = PlacesAndRoadsCases.Rectangle });
            list.Add(new Case { Name = "procgen.places.refused", Run = PlacesAndRoadsCases.Refused });
            list.Add(new Case { Name = "procgen.roads.line", Run = PlacesAndRoadsCases.Line });
            list.Add(new Case { Name = "procgen.roads.ground", Run = PlacesAndRoadsCases.Ground });
            list.Add(new Case { Name = "procgen.roads.seams", Run = PlacesAndRoadsCases.Seams });
            list.Add(new Case { Name = "procgen.roads.network", Run = PlacesAndRoadsCases.Network });
            list.Add(new Case { Name = "procgen.biomes.use", Run = BiomeCases.Use });
            list.Add(new Case { Name = "procgen.biomes.mix", Run = BiomeCases.Mix });
            list.Add(new Case { Name = "procgen.biomes.seams", Run = BiomeCases.Seams });
            list.Add(new Case { Name = "procgen.biomes.everywhere", Run = BiomeCases.Everywhere });
            list.Add(new Case { Name = "procgen.biomes.road", Run = BiomeCases.Road });
            list.Add(new Case { Name = "procgen.biomes.make-in-steps", Run = BiomeCases.MakeInSteps });
            list.Add(new Case { Name = "procgen.biomes.presets", Run = BiomeCases.Presets });
            list.Add(new Case { Name = "procgen.biomes.refused", Run = BiomeCases.Refused });
            list.Add(new Case { Name = "procgen.grow.pieces", Run = GrowingWorldCases.Pieces });
            list.Add(new Case { Name = "procgen.grow.any-order", Run = GrowingWorldCases.AnyOrder });
            list.Add(new Case { Name = "procgen.grow.take-back", Run = GrowingWorldCases.TakeBack });
            list.Add(new Case { Name = "procgen.grow.units", Run = GrowingWorldCases.Units });
            list.Add(new Case { Name = "procgen.grow.camps", Run = GrowingWorldCases.Camps });
            list.Add(new Case { Name = "procgen.grow.ended", Run = GrowingWorldCases.Ended });
        }

        /// <summary>Adds the cases for a unit's animation and players' selections.</summary>
        private static void AddPlaced(List<Case> list)
        {
            list.Add(new Case { Name = "placed.unit-by-name", Run = PlacedCases.UnitByName });
            list.Add(new Case { Name = "placed.unit-gone", Run = PlacedCases.UnitGone });
            list.Add(new Case { Name = "placed.item-by-name", Run = PlacedCases.ItemByName });
            list.Add(new Case { Name = "placed.destructable-by-name", Run = PlacedCases.DestructableByName });
            list.Add(new Case { Name = "placed.destructable-gone", Run = PlacedCases.DestructableGone });
            list.Add(new Case { Name = "placed.sound", Run = PlacedCases.Sound });
            list.Add(new Case { Name = "placed.region-centre", Run = PlacedCases.RegionCentre });
        }

        private static void AddSelection(List<Case> list)
        {
            list.Add(new Case { Name = "animation.calls", Run = SelectionCases.AnimationCalls });
            list.Add(new Case { Name = "animation.gone", Run = SelectionCases.AnimationGone });
            list.Add(new Case { Name = "animation.slam-tag", Run = SelectionCases.AnimationSlamTag });
            list.Add(new Case { Name = "selection.reactions-order", Run = SelectionCases.ReactionsOrder });
            list.Add(new Case { Name = "selection.follows-events", Run = SelectionCases.FollowsEvents });
            list.Add(new Case { Name = "selection.silent-drops", Run = SelectionCases.SilentDrops });
            list.Add(new Case { Name = "selection.read-in-local", Run = SelectionCases.ReadInLocal });
            list.Add(new Case { Name = "selection.select-calls", Run = SelectionCases.SelectCalls });
            list.Add(new Case { Name = "selection.select-unselectable-keeps-selection", Run = SelectionCases.SelectUnselectableKeepsSelection });
            list.Add(new Case { Name = "selection.only-when-wanted", Run = SelectionCases.OnlyWhenWanted });
            list.Add(new Case { Name = "selection.changed-once", Run = KitHudCases.SelectionChangedOnce });
            list.Add(new Case { Name = "teams.numbered", Run = TeamCases.Numbered });
            list.Add(new Case { Name = "teams.players", Run = TeamCases.Players });
            list.Add(new Case { Name = "teams.undeclared", Run = TeamCases.Undeclared });
            list.Add(new Case { Name = "teams.move-sets-alliances", Run = TeamCases.MoveSetsAlliances });
            list.Add(new Case { Name = "teams.move-to-unlisted-refused", Run = TeamCases.MoveToUnlistedRefused });
            list.Add(new Case { Name = "teams.win-and-lose", Run = TeamCases.WinAndLose });
            list.Add(new Case { Name = "teams.second-result-refused", Run = TeamCases.SecondResultRefused });
            list.Add(new Case { Name = "teams.seated-bot-takes-result", Run = TeamCases.SeatedBotTakesResult });
            list.Add(new Case { Name = "teams.draw-ends-neutral", Run = TeamCases.DrawEndsNeutral });
            list.Add(new Case { Name = "teams.game-draw", Run = TeamCases.GameDraw });
            list.Add(new Case { Name = "teams.simulation-seats-alliances", Run = TeamCases.SimulationSeatsTeamAlliances });
            list.Add(new Case { Name = "teams.box-pauses", Run = TeamCases.BoxPauses });
            list.Add(new Case { Name = "teams.kept-running-behind-box", Run = TeamCases.KeptRunningBehindBox });
            list.Add(new Case { Name = "teams.over-team", Run = TeamCases.OverTeam });
            list.Add(new Case { Name = "teams.over-player", Run = TeamCases.OverPlayer });
            list.Add(new Case { Name = "teams.end-refusal-names-over", Run = TeamCases.EndRefusalNamesOver });
            list.Add(new Case { Name = "teams.alliance-once-per-pair", Run = TeamCases.AllianceOncePerPair });
            list.Add(new Case { Name = "teams.alliance-order", Run = TeamCases.AllianceOrder });
            list.Add(new Case { Name = "messages.on-their-machine", Run = MessageCases.OnTheirMachine });
            list.Add(new Case { Name = "messages.error", Run = MessageCases.Error });
            list.Add(new Case { Name = "messages.to-a-team", Run = MessageCases.ToATeam });
            list.Add(new Case { Name = "transports.reactions-order", Run = TransportCases.ReactionsOrder });
            list.Add(new Case { Name = "transports.reads-follow", Run = TransportCases.ReadsFollow });
            list.Add(new Case { Name = "transports.leaving-the-game", Run = TransportCases.LeavingTheGame });
            list.Add(new Case { Name = "transports.scope-drops-cargo", Run = TransportCases.ScopeDropsCargo });
            list.Add(new Case { Name = "transports.burrow-in-and-out", Run = TransportCases.BurrowInAndOut });
            list.Add(new Case { Name = "transports.capacity-and-orders", Run = TransportCases.CapacityAndOrders });
            list.Add(new Case { Name = "transports.several-loads", Run = TransportCases.SeveralLoads });
            list.Add(new Case { Name = "transports.other-players-transport", Run = TransportCases.OtherPlayersTransport });
            list.Add(new Case { Name = "transports.full-or-too-big", Run = TransportCases.FullOrTooBig });
            list.Add(new Case { Name = "transports.pool-skips-transports", Run = TransportCases.PoolSkipsTransports });
            list.Add(new Case { Name = "pool.kept-and-given-out", Run = PoolCases.KeptAndGivenOut });
            list.Add(new Case { Name = "pool.gear-removed", Run = PoolCases.GearRemoved });
            list.Add(new Case { Name = "pool.limits-and-scale-reset", Run = PoolCases.LimitsAndScaleReset });
            list.Add(new Case { Name = "pool.untouched-scale-not-called", Run = PoolCases.UntouchedScaleNotCalled });
            list.Add(new Case { Name = "pool.not-kept", Run = PoolCases.NotKept });
            list.Add(new Case { Name = "pool.morphed-not-kept", Run = PoolCases.MorphedNotKept });
            list.Add(new Case { Name = "pool.summoned-not-kept", Run = PoolCases.SummonedNotKept });
            list.Add(new Case { Name = "pool.scope-ends", Run = PoolCases.ScopeEnds });
            list.Add(new Case { Name = "pool.added-ability-taken-off", Run = PoolCases.AddedAbilityTakenOff });
            list.Add(new Case { Name = "pool.ability-level-and-cooldown-put-back", Run = PoolCases.AbilityLevelAndCooldownPutBack });
            list.Add(new Case { Name = "pool.numbers-put-back", Run = PoolCases.NumbersPutBack });
            list.Add(new Case { Name = "pool.team-colour-goes-with-owner", Run = PoolCases.TeamColourGoesWithOwner });
            list.Add(new Case { Name = "pool.marked-units-not-kept", Run = PoolCases.MarkedUnitsNotKept });
            list.Add(new Case { Name = "pool.added-then-removed-kept", Run = PoolCases.AddedThenRemovedKept });
            list.Add(new Case { Name = "pool.slow-that-ran-out-kept", Run = PoolCases.SlowThatRanOutKept });
            list.Add(new Case { Name = "pool.slow-still-on-kept", Run = PoolCases.SlowStillOnKept });
            list.Add(new Case { Name = "pool.typed-base-kept", Run = PoolCases.TypedBaseKept });
            list.Add(new Case { Name = "pool.own-base-written-back", Run = PoolCases.OwnBaseWrittenBack });
            list.Add(new Case { Name = "pool.ability-number-stats-not-kept", Run = PoolCases.AbilityNumberStatsNotKept });
            list.Add(new Case { Name = "pool.worn-item-not-clean", Run = PoolCases.WornItemNotClean });
            list.Add(new Case { Name = "pool.scale-is-the-machines-own", Run = PoolCases.ScaleIsTheMachinesOwn });
            list.Add(new Case { Name = "pool.stats-released-in-order-of-use", Run = PoolCases.StatsReleasedInOrderOfUse });
            list.Add(new Case { Name = "teams.alliance-from-the-game", Run = TeamCases.AllianceFromTheGame });
            list.Add(new Case { Name = "teams.alliance-listened-when-reacted", Run = TeamCases.AllianceListenedWhenReacted });
            list.Add(new Case { Name = "teams.alliance-team-move", Run = TeamCases.AllianceTeamMove });
        }

        /// <summary>Adds the cases of the frames' children a game of several people does not ask for.</summary>
        private static void AddFramesSeveralPeople(List<Case> list)
        {
            list.Add(new Case { Name = "kit.game-button-several-people-ask-no-children", Run = GameButtonCases.SeveralPeopleAskNoChildrenOfTheButtons });
            list.Add(new Case { Name = "kit.game-button-a-computer-is-not-a-person", Run = GameButtonCases.AComputerIsNotAPerson });
#if DEBUG
            list.Add(new Case { Name = "debug.hud.frame-tree-several-people-leaves-buttons", Run = HudCases.FrameTreeLeavesTheButtonsOfSeveralPeople });
#endif
        }

        /// <summary>Adds the cases of what the map hears while the pool gives a unit out.</summary>
        private static void AddPoolOrder(List<Case> list)
        {
            list.Add(new Case { Name = "pool.given-out-hearing-orders", Run = PoolCases.GivenOutHearingOrders });
            list.Add(new Case { Name = "pool.given-out-hearing-owners", Run = PoolCases.GivenOutHearingOwners });
            list.Add(new Case { Name = "pool.given-out-to-a-class-hearing-owners", Run = PoolCases.GivenOutToAClassHearingOwners });
            list.Add(new Case { Name = "pool.given-out-hearing-everything", Run = PoolCases.GivenOutHearingEverything });
            list.Add(new Case { Name = "pool.failure-leaves-the-unit-kept", Run = PoolCases.FailureLeavesTheUnitKept });
            list.Add(new Case { Name = "pool.removed-kept-unit-passed-over", Run = PoolCases.RemovedKeptUnitPassedOver });
            list.Add(new Case { Name = "pool.helper-type-refused", Run = PoolCases.HelperTypeRefused });
            list.Add(new Case { Name = "areas.pooled-unit-given-out-into-an-area", Run = AreaCases.PooledUnitGivenOutIntoAnArea });
            list.Add(new Case { Name = "areas.pooled-unit-given-out-into-the-same-area", Run = AreaCases.PooledUnitGivenOutIntoTheSameArea });
            list.Add(new Case { Name = "areas.pooled-unit-while-the-map-makes-another", Run = AreaCases.PooledUnitWhileTheMapMakesAnother });
            list.Add(new Case { Name = "areas.pooled-unit-making-another-unit", Run = AreaCases.PooledUnitMakingAnotherUnit });
            list.Add(new Case { Name = "areas.pooled-unit-given-out-into-two-areas", Run = AreaCases.PooledUnitGivenOutIntoTwoAreas });
            list.Add(new Case { Name = "areas.pooled-unit-given-out-and-ended-before-the-check", Run = AreaCases.PooledUnitGivenOutAndEndedBeforeTheCheck });
            list.Add(new Case { Name = "areas.pooled-unit-given-out-refused-by-accepts", Run = AreaCases.PooledUnitGivenOutRefusedByAccepts });
        }

        /// <summary>Adds the cases for dummy casters.</summary>
        private static void AddDummies(List<Case> list)
        {
            list.Add(new Case { Name = "fake.dummy-effect-in-order", Run = FakeGameCases.DummyEffectInOrder });
            list.Add(new Case { Name = "fake.dummy-wrong-kind", Run = FakeGameCases.DummyWrongKind });
            list.Add(new Case { Name = "fake.dummy-hidden-target", Run = FakeGameCases.DummyHiddenTarget });
            list.Add(new Case { Name = "fake.dummy-channel-stop", Run = FakeGameCases.DummyChannelStop });
            list.Add(new Case { Name = "dummy.registry", Run = DummyCases.Registry });
            list.Add(new Case { Name = "dummy.cast-on", Run = DummyCases.CastOn });
            list.Add(new Case { Name = "dummy.cast-at", Run = DummyCases.CastAt });
            list.Add(new Case { Name = "dummy.cast-around", Run = DummyCases.CastAround });
            list.Add(new Case { Name = "dummy.level", Run = DummyCases.Level });
            list.Add(new Case { Name = "dummy.player", Run = DummyCases.ForPlayer });
            list.Add(new Case { Name = "dummy.refused", Run = DummyCases.Refused });
            list.Add(new Case { Name = "dummy.gone-or-dead-caster", Run = DummyCases.GoneOrDeadCaster });
            list.Add(new Case { Name = "dummy.ended-scope", Run = DummyCases.EndedScope });
            list.Add(new Case { Name = "dummy.fog", Run = DummyCases.Fog });
            list.Add(new Case { Name = "dummy.held-order", Run = DummyCases.HeldOrder });
            list.Add(new Case { Name = "dummy.nested", Run = DummyCases.Nested });
            list.Add(new Case { Name = "dummy.fifty-at-once", Run = DummyCases.FiftyAtOnce });
            list.Add(new Case { Name = "dummy.hidden", Run = DummyCases.Hidden });
            list.Add(new Case { Name = "dummy.no-cast-reactions", Run = DummyCases.NoCastReactions });
            list.Add(new Case { Name = "dummy.hit-credit", Run = DummyCases.HitCredit });
            list.Add(new Case { Name = "dummy.kill-credit", Run = DummyCases.KillCredit });
            list.Add(new Case { Name = "dummy.kill-of-itself", Run = DummyCases.KillOfItself });
            list.Add(new Case { Name = "dummy.player-credit", Run = DummyCases.PlayerCredit });
            list.Add(new Case { Name = "dummy.spell-buff", Run = DummyCases.SpellBuff });
            list.Add(new Case { Name = "dummy.caster-gone-between-hits", Run = DummyCases.CasterGoneBetweenHits });
            list.Add(new Case { Name = "dummy.package-hit-credit", Run = DummyCases.PackageHitCredit });
            list.Add(new Case { Name = "dummy.reuse", Run = DummyCases.Reuse });
            list.Add(new Case { Name = "dummy.busy-duration", Run = DummyCases.BusyDuration });
            list.Add(new Case { Name = "dummy.channel-stop", Run = DummyCases.ChannelStop });
            list.Add(new Case { Name = "dummy.scope-ends-in-effect", Run = DummyCases.ScopeEndsInEffect });
            list.Add(new Case { Name = "dummy.owner-change", Run = DummyCases.OwnerChange });
            list.Add(new Case { Name = "dummy.never-removed", Run = DummyCases.NeverRemoved });
            list.Add(new Case { Name = "dummy.package-unknown-target", Run = DummyCases.PackageUnknownTarget });
        }

        private static void AddLoad(List<Case> list)
        {
            list.Add(new Case { Name = "load.undone-links-break-strings", Run = LoadCases.UndoneLinksBreakStrings });
            list.Add(new Case { Name = "load.relink-mends-strings", Run = LoadCases.RelinkMendsStrings });
            list.Add(new Case { Name = "load.relink-twice", Run = LoadCases.RelinkTwice });
        }

        private static void AddPlayerFiles(List<Case> list)
        {
            list.Add(new Case { Name = "code.encode", Run = CodeLetterCases.Encode });
            list.Add(new Case { Name = "code.decode-tolerant", Run = CodeLetterCases.DecodeTolerant });
            list.Add(new Case { Name = "code.decode-bad", Run = CodeLetterCases.DecodeBad });
            list.Add(new Case { Name = "code.round-trip", Run = CodeLetterCases.RoundTrip });
            list.Add(new Case { Name = "objects.id-text", Run = ObjectIdTextCases.IdText });
            list.Add(new Case { Name = "bytes.int-sizes", Run = ByteCases.IntSizes });
            list.Add(new Case { Name = "bytes.round-trip", Run = ByteCases.RoundTrip });
            list.Add(new Case { Name = "bytes.layout", Run = ByteCases.Layout });
            list.Add(new Case { Name = "bytes.code", Run = ByteCases.Code });
            list.Add(new Case { Name = "bytes.past-the-end", Run = ByteCases.PastTheEnd });
            list.Add(new Case { Name = "file.escape-round-trip", Run = FileCases.EscapeRoundTrip });
            list.Add(new Case { Name = "file.escaped-is-safe", Run = FileCases.EscapedIsSafe });
            list.Add(new Case { Name = "file.pieces", Run = FileCases.Pieces });
            list.Add(new Case { Name = "file.empty-pieces", Run = FileCases.EmptyPieces });
            list.Add(new Case { Name = "file.no-letter-start", Run = FileCases.NoLetterStart });
            list.Add(new Case { Name = "file.longest-line-fits", Run = FileCases.LongestLineFits });
            list.Add(new Case { Name = "file.write-then-read", Run = FileCases.WriteThenRead });
            list.Add(new Case { Name = "file.rewrite-after-read", Run = FileCases.RewriteAfterRead });
            list.Add(new Case { Name = "file.rewrite-while-writes-wait", Run = FileCases.RewriteWhileWritesWait });
            list.Add(new Case { Name = "file.raw-rewrite-after-read", Run = FileCases.RawRewriteAfterRead });
            list.Add(new Case { Name = "file.installed-folder", Run = FileCases.InstalledFolder });
            list.Add(new Case { Name = "file.other-players-file", Run = FileCases.OtherPlayersFile });
            list.Add(new Case { Name = "file.missing-file", Run = FileCases.MissingFile });
            list.Add(new Case { Name = "file.bad-path", Run = FileCases.BadPath });
            list.Add(new Case { Name = "file.too-long", Run = FileCases.TooLong });
            list.Add(new Case { Name = "file.raw-texts", Run = FileCases.RawTexts });
            list.Add(new Case { Name = "file.write-as", Run = FileCases.WriteAs });
            list.Add(new Case { Name = "file.write-and-write-as-share-a-file", Run = FileCases.WriteAndWriteAsShareAFile });
            list.Add(new Case { Name = "file.paths-fold-case-and-slashes", Run = FileCases.PathsFoldCaseAndSlashes });
            list.Add(new Case { Name = "file.read-as-one-tooltip", Run = FileCases.ReadAsOneTooltip });
            list.Add(new Case { Name = "file.raw-bad-path", Run = FileCases.RawBadPath });
            list.Add(new Case { Name = "file.write-waits-for-echo", Run = FileCases.WriteWaitsForEcho });
            list.Add(new Case { Name = "file.replay-writes-nothing", Run = FileCases.ReplayWritesNothing });
            list.Add(new Case { Name = "file.read-file-here", Run = FileCases.ReadFileHere });
            list.Add(new Case { Name = "game.is-replay", Run = FileCases.GameIsReplay });
            list.Add(new Case { Name = "game.is-replay-in-replay", Run = FileCases.GameIsReplayInReplay });
            list.Add(new Case { Name = "file.read-file-from-another-machine", Run = FileCases.ReadFileFromAnotherMachine });
            list.Add(new Case { Name = "file.read-file-missing", Run = FileCases.ReadFileMissing });
            list.Add(new Case { Name = "seal.sha256-published", Run = SealCases.Sha256Published });
            list.Add(new Case { Name = "seal.hmac-published", Run = SealCases.HmacPublished });
            list.Add(new Case { Name = "seal.chacha-published", Run = SealCases.ChaChaPublished });
            list.Add(new Case { Name = "seal.round-trip", Run = SealCases.RoundTrip });
            list.Add(new Case { Name = "seal.refused", Run = SealCases.Refused });
            list.Add(new Case { Name = "seal.pinned", Run = SealCases.Pinned });
            list.Add(new Case { Name = "seal.letters", Run = SealCases.Letters });
            list.Add(new Case { Name = "file.encrypted-round-trip", Run = FileCases.EncryptedRoundTrip });
            list.Add(new Case { Name = "file.encrypted-shared", Run = FileCases.EncryptedShared });
            list.Add(new Case { Name = "file.encrypted-changed", Run = FileCases.EncryptedChanged });
            list.Add(new Case { Name = "file.encrypted-not-its-own", Run = FileCases.EncryptedNotItsOwn });
            list.Add(new Case { Name = "file.encrypted-no-key", Run = FileCases.EncryptedNoKey });
            list.Add(new Case { Name = "share.each-type", Run = ShareCases.ShareEachType });
            list.Add(new Case { Name = "share.computer-default", Run = ShareCases.ShareComputer });
            list.Add(new Case { Name = "log.waits-for-the-replay-guard", Run = LogCases.WaitsForTheReplayGuard });
            list.Add(new Case { Name = "log.not-written-in-a-replay", Run = LogCases.NotWrittenInAReplay });
        }

        private static void AddJson(List<Case> list)
        {
            list.Add(new Case { Name = "json.write", Run = JsonCases.Write });
            list.Add(new Case { Name = "json.parse-back", Run = JsonCases.ParseBack });
            list.Add(new Case { Name = "json.numbers", Run = JsonCases.Numbers });
            list.Add(new Case { Name = "json.negative-zero", Run = JsonCases.NegativeZero });
            list.Add(new Case { Name = "json.escapes", Run = JsonCases.Escapes });
            list.Add(new Case { Name = "json.order", Run = JsonCases.Order });
            list.Add(new Case { Name = "json.bad", Run = JsonCases.Bad });
            list.Add(new Case { Name = "json.depth", Run = JsonCases.Depth });
            list.Add(new Case { Name = "json.parents", Run = JsonCases.Parents });
            list.Add(new Case { Name = "json.kinds", Run = JsonCases.Kinds });
            list.Add(new Case { Name = "json.through-a-file", Run = JsonCases.ThroughAFile });
            list.Add(new Case { Name = "chat.heard", Run = ChatCases.Heard });
            list.Add(new Case { Name = "chat.only-its-word", Run = ChatCases.OnlyItsWord });
            list.Add(new Case { Name = "chat.ends", Run = ChatCases.Ends });
            list.Add(new Case { Name = "chat.two-of-one-name", Run = ChatCases.TwoOfOneName });
            list.Add(new Case { Name = "chat.listens-once", Run = ChatCases.ListensOnce });
            list.Add(new Case { Name = "chat.prefix", Run = ChatCases.Prefix });
            list.Add(new Case { Name = "chat.exact", Run = ChatCases.Exact });
            list.Add(new Case { Name = "chat.listener", Run = ChatCases.Listener });
            list.Add(new Case { Name = "chat.listener-ends", Run = ChatCases.ListenerEnds });
            list.Add(new Case { Name = "chat.listener-listens-once", Run = ChatCases.ListenerListensOnce });
            list.Add(new Case { Name = "chat.ended-let-go", Run = ChatCases.EndedLetGo });
            list.Add(new Case { Name = "chat.made-and-ended-by-a-handler", Run = ChatCases.MadeAndEndedByAHandler });
            list.Add(new Case { Name = "chat.bad-name-refused", Run = ChatCases.BadNameRefused });
            list.Add(new Case { Name = "save.round-trip", Run = SaveCases.RoundTrip });
            list.Add(new Case { Name = "save.typing-tolerated", Run = SaveCases.TypingTolerated });
            list.Add(new Case { Name = "save.bad-codes", Run = SaveCases.BadCodes });
            list.Add(new Case { Name = "save.other-name", Run = SaveCases.OtherName });
            list.Add(new Case { Name = "save.other-class", Run = SaveCases.OtherClass });
            list.Add(new Case { Name = "save.other-key", Run = SaveCases.OtherKey });
            list.Add(new Case { Name = "save.type-changed", Run = SaveCases.TypeChanged });
            list.Add(new Case { Name = "save.no-plain-numbers", Run = SaveCases.NoPlainNumbers });
            list.Add(new Case { Name = "save.ids-take-four", Run = SaveCases.IdsTakeFour });
            list.Add(new Case { Name = "save.dashes", Run = SaveCases.Dashes });
            list.Add(new Case { Name = "save.lines-of-a-save", Run = SaveCases.LinesOfASave });
            list.Add(new Case { Name = "save.too-long-to-type-not-reported", Run = SaveCases.TooLongToTypeNotReported });
            list.Add(new Case { Name = "save.parts-join", Run = SaveCases.PartsJoin });
            list.Add(new Case { Name = "save.parts-refused", Run = SaveCases.PartsRefused });
            list.Add(new Case { Name = "save.parts-of-players", Run = SaveCases.PartsOfPlayers });
            list.Add(new Case { Name = "save.parts-one-tag", Run = SaveCases.PartsOfSavesWithOneTag });
            list.Add(new Case { Name = "save.parts-in-chat", Run = SaveCases.PartsInChat });
            list.Add(new Case { Name = "save.before-seals-are-no-save", Run = SaveCases.BeforeSealsAreNoSave });
            list.Add(new Case { Name = "save.load-from-file", Run = SaveCases.LoadFromFile });
            list.Add(new Case { Name = "save.load-after-save-after-load", Run = SaveCases.LoadAfterSaveAfterLoad });
            list.Add(new Case { Name = "save.load-missing", Run = SaveCases.LoadMissing });
            list.Add(new Case { Name = "save.load-edited", Run = SaveCases.LoadEdited });
            list.Add(new Case { Name = "save.slots", Run = SaveCases.Slots });
            list.Add(new Case { Name = "save.bad-slot", Run = SaveCases.BadSlot });
            list.Add(new Case { Name = "save.load-scope-ended", Run = SaveCases.LoadScopeEnded });
        }

        private static void AddShare(List<Case> list)
        {
            list.Add(new Case { Name = "share.short-answer", Run = ShareCases.ShortAnswer });
            list.Add(new Case { Name = "share.long-answer", Run = ShareCases.LongAnswer });
            list.Add(new Case { Name = "share.zero-byte", Run = ShareCases.ZeroByte });
            list.Add(new Case { Name = "share.null-and-empty", Run = ShareCases.NullAndEmpty });
            list.Add(new Case { Name = "share.other-machine", Run = ShareCases.OtherMachine });
            list.Add(new Case { Name = "share.two-in-flight", Run = ShareCases.TwoInFlight });
            list.Add(new Case { Name = "share.wrong-sender", Run = ShareCases.WrongSender });
            list.Add(new Case { Name = "share.scope-ended", Run = ShareCases.ScopeEnded });
            list.Add(new Case { Name = "share.leave-halfway", Run = ShareCases.LeaveHalfway });
            list.Add(new Case { Name = "share.computer", Run = ShareCases.Computer });
            list.Add(new Case { Name = "share.read-is-local", Run = ShareCases.ReadIsLocal });
            list.Add(new Case { Name = "realtime.epoch", Run = RealTimeCases.Epoch });
            list.Add(new Case { Name = "realtime.known-day", Run = RealTimeCases.KnownDay });
            list.Add(new Case { Name = "realtime.leap-day", Run = RealTimeCases.LeapDay });
            list.Add(new Case { Name = "realtime.last", Run = RealTimeCases.Last });
            list.Add(new Case { Name = "realtime.before-epoch", Run = RealTimeCases.BeforeEpoch });
            list.Add(new Case { Name = "realtime.add-across", Run = RealTimeCases.AddAcross });
            list.Add(new Case { Name = "realtime.compare", Run = RealTimeCases.Compare });
            list.Add(new Case { Name = "realtime.now-moves", Run = RealTimeCases.NowMoves });
            list.Add(new Case { Name = "realtime.local-now", Run = RealTimeCases.LocalNow });
            list.Add(new Case { Name = "realtime.start-waits", Run = RealTimeCases.StartWaits });
            list.Add(new Case { Name = "realtime.start-without-date", Run = RealTimeCases.StartWithoutDate });
            list.Add(new Case { Name = "realtime.first-person-leaves", Run = RealTimeCases.FirstPersonLeaves });
            list.Add(new Case { Name = "realtime.after-load", Run = RealTimeCases.AfterLoad });
        }

        /// <summary>Adds the cases for the buffs the game puts on: the fake world's game buffs, then the watch.</summary>
        private static void AddSpellBuffs(List<Case> list)
        {
            list.Add(new Case { Name = "fake.game-buff-reads", Run = SpellBuffCases.FakeGameBuffReads });
            list.Add(new Case { Name = "fake.spell-hit-order", Run = SpellBuffCases.FakeSpellHitOrder });
            list.Add(new Case { Name = "fake.buff-off-at-death", Run = SpellBuffCases.FakeBuffOffAtDeath });
            list.Add(new Case { Name = "fake.aura", Run = SpellBuffCases.FakeAura });
            list.Add(new Case { Name = "spellbuff.after-hit", Run = SpellBuffCases.AfterHit });
            list.Add(new Case { Name = "spellbuff.hit-sees-it", Run = SpellBuffCases.HitSeesIt });
            list.Add(new Case { Name = "spellbuff.no-hit-cast", Run = SpellBuffCases.NoHitCast });
            list.Add(new Case { Name = "spellbuff.area", Run = SpellBuffCases.Area });
            list.Add(new Case { Name = "spellbuff.aura", Run = SpellBuffCases.Aura });
            list.Add(new Case { Name = "spellbuff.given-again", Run = SpellBuffCases.GivenAgain });
            list.Add(new Case { Name = "spellbuff.ends-with-game", Run = SpellBuffCases.EndsWithGame });
            list.Add(new Case { Name = "spellbuff.sweep", Run = SpellBuffCases.Sweep });
            list.Add(new Case { Name = "spellbuff.removed-from-code", Run = SpellBuffCases.RemovedFromCode });
            list.Add(new Case { Name = "spellbuff.death", Run = SpellBuffCases.Death });
            list.Add(new Case { Name = "spellbuff.unit-removed", Run = SpellBuffCases.UnitRemoved });
            list.Add(new Case { Name = "spellbuff.apply-refused", Run = SpellBuffCases.ApplyRefused });
            list.Add(new Case { Name = "spellbuff.plain-attack-gives-nothing", Run = SpellBuffCases.PlainAttackGivesNothing });
            list.Add(new Case { Name = "spellbuff.onapply-damage-does-not-loop", Run = SpellBuffCases.OnApplyDamageDoesNotLoop });
            list.Add(new Case { Name = "spellbuff.dead-holder-gives-nothing", Run = SpellBuffCases.DeadHolderGivesNothing });
            list.Add(new Case { Name = "spellbuff.self-buff", Run = SpellBuffCases.SelfBuff });
            list.Add(new Case { Name = "spellbuff.stray-target-area", Run = SpellBuffCases.StrayTargetArea });
            list.Add(new Case { Name = "spellbuff.step-survives-ends", Run = SpellBuffCases.StepSurvivesEnds });
            list.Add(new Case { Name = "spellbuff.equal-auras-keep-source", Run = SpellBuffCases.EqualAurasKeepSource });
            list.Add(new Case { Name = "spellbuff.hit-and-cast-once", Run = SpellBuffCases.HitAndCastOnce });
            list.Add(new Case { Name = "spellbuff.sweep-finds-holders-first", Run = SpellBuffCases.SweepFindsHoldersFirst });
        }

        /// <summary>Adds the cases for holders: a component or buff held by a scope ends with its last holder.</summary>
        private static void AddHolds(List<Case> list)
        {
            list.Add(new Case { Name = "hold.ends-with-holder", Run = HoldCases.EndsWithHolder });
            list.Add(new Case { Name = "hold.two-components", Run = HoldCases.TwoComponents });
            list.Add(new Case { Name = "hold.ended-holder", Run = HoldCases.EndedHolder });
            list.Add(new Case { Name = "hold.removed-releases", Run = HoldCases.RemovedReleases });
            list.Add(new Case { Name = "hold.end-inside-reaction", Run = HoldCases.EndInsideReaction });
            list.Add(new Case { Name = "buff.held-shared", Run = HoldCases.HeldShared });
            list.Add(new Case { Name = "buff.held-duration-first", Run = HoldCases.HeldDurationFirst });
            list.Add(new Case { Name = "buff.held-then-unheld", Run = HoldCases.HeldThenUnheld });
            list.Add(new Case { Name = "buff.held-separate", Run = HoldCases.HeldSeparate });
            list.Add(new Case { Name = "buff.held-removed", Run = HoldCases.HeldRemoved });
            list.Add(new Case { Name = "buff.strongest-up", Run = HoldCases.StrongestUp });
            list.Add(new Case { Name = "buff.strongest-down", Run = HoldCases.StrongestDown });
            list.Add(new Case { Name = "buff.strongest-tie", Run = HoldCases.StrongestTie });
            list.Add(new Case { Name = "buff.strongest-last", Run = HoldCases.StrongestLast });
            list.Add(new Case { Name = "buff.strongest-timed", Run = HoldCases.StrongestTimed });
            list.Add(new Case { Name = "buff.strongest-handover", Run = HoldCases.StrongestHandover });
            list.Add(new Case { Name = "buff.held-refresh-holds-first", Run = HoldCases.RefreshHoldsFirst });
            list.Add(new Case { Name = "buff.held-refresh-ends-itself", Run = HoldCases.RefreshEndsItself });
            list.Add(new Case { Name = "buff.held-same-holder-once", Run = HoldCases.SameHolderOnce });
            list.Add(new Case { Name = "buff.strongest-same-holder-updates", Run = HoldCases.StrongestSameHolderUpdates });
            list.Add(new Case { Name = "buff.unheld-then-held-ends", Run = HoldCases.UnheldThenHeldEnds });
            list.Add(new Case { Name = "buff.unheld-lasting-stays", Run = HoldCases.UnheldLastingStays });
            list.Add(new Case { Name = "buff.held-holder-ends-in-onapply", Run = HoldCases.HolderEndsInOnApply });
            list.Add(new Case { Name = "buff.strongest-holder-ends-in-onapply", Run = HoldCases.StrongestHolderEndsInOnApply });
            list.Add(new Case { Name = "item.carry-gift", Run = CarryCases.Gift });
            list.Add(new Case { Name = "item.carry-two-boots", Run = CarryCases.TwoBoots });
            list.Add(new Case { Name = "item.powerup-pickup", Run = CarryCases.PowerupPickUp });
            list.Add(new Case { Name = "item.carry-bag-then-equip", Run = CarryCases.BagThenEquip });
            list.Add(new Case { Name = "item.carry-death", Run = CarryCases.Death });
            list.Add(new Case { Name = "item.carry-item-gone", Run = CarryCases.ItemGone });
            list.Add(new Case { Name = "item.carry-carrier-gone", Run = CarryCases.CarrierGone });
            list.Add(new Case { Name = "item.carry-bag-is-quiet", Run = CarryCases.BagIsQuiet });
            list.Add(new Case { Name = "item.carry-slot-move", Run = CarryCases.SlotMove });
            list.Add(new Case { Name = "item.carry-game-drop", Run = CarryCases.GameDrop });
            list.Add(new Case { Name = "item.carry-given-on-in-drop", Run = CarryCases.GivenOnInDrop });
        }

        /// <summary>Adds the cases for the log: a map's own lines, and the log file's lines and timing.</summary>
        private static void AddLog(List<Case> list)
        {
            list.Add(new Case { Name = "log.map-line", Run = LogCases.MapLine });
            list.Add(new Case { Name = "log.file-keeps-last-lines", Run = LogCases.KeepsLastLines });
            list.Add(new Case { Name = "log.file-splits-long-lines", Run = LogCases.SplitsLongLines });
            list.Add(new Case { Name = "log.file-splits-between-letters", Run = LogCases.SplitsBetweenLetters });
            list.Add(new Case { Name = "log.file-splits-letters-of-two-bytes", Run = LogCases.SplitsLettersOfTwoBytes });
            list.Add(new Case { Name = "log.file-splits-with-no-letter-start", Run = LogCases.SplitsWithNoLetterStart });
            list.Add(new Case { Name = "log.file-written-at-once", Run = LogCases.WritesAtOnce });
            list.Add(new Case { Name = "log.file-writes-at-most-once-a-second", Run = LogCases.WritesAtMostOnceASecond });
            list.Add(new Case { Name = "log.ring-slots", Run = LogCases.RingSlots });
        }

        /// <summary>Adds the cases for the game clock and the time of day.</summary>
        private static void AddDay(List<Case> list)
        {
            list.Add(new Case { Name = "day.game-time", Run = DayCases.GameTime });
            list.Add(new Case { Name = "day.time-of-day", Run = DayCases.TimeOfDay });
            list.Add(new Case { Name = "day.time-of-day-wraps", Run = DayCases.TimeOfDayWraps });
            list.Add(new Case { Name = "day.is-day", Run = DayCases.IsDay });
            list.Add(new Case { Name = "day.maps-own-day", Run = DayCases.MapsOwnDay });
            list.Add(new Case { Name = "day.over-midnight", Run = DayCases.DayOverMidnight });
            list.Add(new Case { Name = "day.speed", Run = DayCases.DaySpeed });
            list.Add(new Case { Name = "day.stopped", Run = DayCases.DayStopped });
            list.Add(new Case { Name = "day.dawn-and-dusk", Run = DayCases.DawnAndDusk });
            list.Add(new Case { Name = "day.jumps", Run = DayCases.DayJumps });
            list.Add(new Case { Name = "day.backward", Run = DayCases.DayBackward });
            list.Add(new Case { Name = "day.maps-own-dawn", Run = DayCases.MapsOwnDawn });
            list.Add(new Case { Name = "day.set-in-dawn", Run = DayCases.SetInDawn });
        }

        /// <summary>Adds the cases for colours, coloured text, time as text and random numbers.</summary>
        private static void AddText(List<Case> list)
        {
            list.Add(new Case { Name = "color.parts", Run = ColorCases.Parts });
            list.Add(new Case { Name = "color.parts-kept-within", Run = ColorCases.PartsKeptWithin });
            list.Add(new Case { Name = "color.equality", Run = ColorCases.Equality });
            list.Add(new Case { Name = "color.html", Run = ColorCases.Html });
            list.Add(new Case { Name = "color.lerp", Run = ColorCases.Lerp });
            list.Add(new Case { Name = "color.from-hsv", Run = ColorCases.FromHsv });
            list.Add(new Case { Name = "color.shades", Run = ColorCases.Shades });
            list.Add(new Case { Name = "color.named", Run = ColorCases.Named });
            list.Add(new Case { Name = "color.player-colors", Run = ColorCases.PlayerColors });
            list.Add(new Case { Name = "color.colored-name", Run = ColorCases.ColoredName });
            list.Add(new Case { Name = "color.unit-tint", Run = ColorCases.UnitTint });
            list.Add(new Case { Name = "text.colored", Run = TextEffectCases.Colored });
            list.Add(new Case { Name = "text.rainbow", Run = TextEffectCases.Rainbow });
            list.Add(new Case { Name = "text.rainbow-shift", Run = TextEffectCases.RainbowShift });
            list.Add(new Case { Name = "text.gradient", Run = TextEffectCases.Gradient });
            list.Add(new Case { Name = "text.spaces-and-shared-codes", Run = TextEffectCases.SpacesAndSharedCodes });
            list.Add(new Case { Name = "text.breaks-and-codes", Run = TextEffectCases.BreaksAndCodes });
            list.Add(new Case { Name = "text.whole-letters", Run = TextEffectCases.WholeLetters });
            list.Add(new Case { Name = "text.long-text-shares-codes", Run = TextEffectCases.LongTextSharesCodes });
            list.Add(new Case { Name = "text.long-text-letter-by-letter", Run = TextEffectCases.LongTextLetterByLetter });
            list.Add(new Case { Name = "text.sweep", Run = TextEffectCases.Sweep });
            list.Add(new Case { Name = "text.sweep-enters", Run = TextEffectCases.SweepEnters });
            list.Add(new Case { Name = "text.sweep-shapes", Run = TextEffectCases.SweepShapes });
            list.Add(new Case { Name = "text.sweep-repeating", Run = TextEffectCases.SweepRepeating });
            list.Add(new Case { Name = "text.sweep-long-text", Run = TextEffectCases.SweepLongText });
            list.Add(new Case { Name = "text.moving-effect", Run = TextEffectCases.MovingEffect });
            list.Add(new Case { Name = "text.alternate", Run = TextEffectCases.Alternate });
            list.Add(new Case { Name = "text.confetti", Run = TextEffectCases.Confetti });
            list.Add(new Case { Name = "text.highlight", Run = TextEffectCases.Highlight });
            list.Add(new Case { Name = "text.clock", Run = TextEffectCases.Clock });
            list.Add(new Case { Name = "text.time-of-day", Run = TextEffectCases.TimeOfDay });
            list.Add(new Case { Name = "text.to-int", Run = TextEffectCases.ToInt });
            list.Add(new Case { Name = "text.to-real", Run = TextEffectCases.ToReal });
            list.Add(new Case { Name = "ticks.cadence", Run = TicksCases.Cadence });
            list.Add(new Case { Name = "ticks.offsets", Run = TicksCases.Offsets });
            list.Add(new Case { Name = "ticks.queue-order", Run = TicksCases.QueueOrder });
            list.Add(new Case { Name = "ticks.removal-during-tick", Run = TicksCases.RemovalDuringTick });
            list.Add(new Case { Name = "ticks.add-during-tick", Run = TicksCases.AddDuringTick });
            list.Add(new Case { Name = "ticks.add-in-command", Run = TicksCases.AddInCommand });
            list.Add(new Case { Name = "ticks.errors-do-not-stop-others", Run = TicksCases.ErrorsDoNotStopOthers });
            list.Add(new Case { Name = "ticks.deterministic", Run = TicksCases.Deterministic });
            list.Add(new Case { Name = "ticks.master-timer", Run = TicksCases.MasterTimer });
            list.Add(new Case { Name = "ticks.end-inside-tick", Run = TicksCases.EndInsideTick });
            list.Add(new Case { Name = "dice.seeded-sequence", Run = DiceCases.SeededSequence });
            list.Add(new Case { Name = "dice.int-bounds", Run = DiceCases.IntBounds });
            list.Add(new Case { Name = "dice.real-and-chance", Run = DiceCases.RealAndChance });
            list.Add(new Case { Name = "dice.real-top-draw", Run = DiceCases.RealTopDraw });
            list.Add(new Case { Name = "dice.pick-and-shuffle", Run = DiceCases.PickAndShuffle });
            list.Add(new Case { Name = "dice.weighted-pick", Run = DiceCases.WeightedPick });
            list.Add(new Case { Name = "dice.game-generator", Run = DiceCases.GameGenerator });
            list.Add(new Case { Name = "dice.native-real", Run = DiceCases.NativeRealDraw });
            list.Add(new Case { Name = "lua-library.call-through-binding", Run = LuaLibraryCases.CallThroughBinding });
        }

        /// <summary>Adds the cases for explicit scopes: what code makes belongs to the scope named where it is made.</summary>
        private static void AddScope(List<Case> list)
        {
            list.Add(new Case { Name = "scope.after-belongs-to-its-scope", Run = ScopeCases.AfterBelongsToItsScope });
            list.Add(new Case { Name = "scope.every-belongs-to-its-scope", Run = ScopeCases.EveryBelongsToItsScope });
            list.Add(new Case { Name = "scope.many-children-in-a-list", Run = ScopeCases.ManyChildrenInAList });
            list.Add(new Case { Name = "scope.death-after-is-the-units", Run = ScopeCases.DeathAfterIsTheUnits });
            list.Add(new Case { Name = "scope.impact-after-is-the-missiles", Run = ContactCases.ImpactAfterIsTheMissiles });
            list.Add(new Case { Name = "scope.struck-after-is-the-units", Run = ContactCases.StruckAfterIsTheUnits });
            list.Add(new Case { Name = "scope.pair-after-is-the-interactions", Run = PairCases.PairAfterIsTheInteractions });
            list.Add(new Case { Name = "scope.part-after-runs", Run = PairCases.PartAfterRuns });
            list.Add(new Case { Name = "scope.helper-uses-its-scope", Run = ScopeCases.HelperUsesItsScope });
            list.Add(new Case { Name = "scope.create-adopts", Run = ContactCases.CreateAdopts });
            list.Add(new Case { Name = "scope.missile-has-no-default", Run = ContactCases.MissileHasNoDefault });
            list.Add(new Case { Name = "scope.interact-ends-with-scope-or-holder", Run = PairCases.InteractEndsWithScopeOrHolder });
            list.Add(new Case { Name = "scope.made-in-ended-scope-ends", Run = ContactCases.MadeInEndedScopeEnds });
            list.Add(new Case { Name = "scope.timer-ended-as-made-is-reported", Run = ScopeCases.TimerEndedAsMadeIsReported });
            list.Add(new Case { Name = "scope.timer-in-ended-scope-is-reported", Run = ScopeCases.TimerInEndedScopeIsReported });
            list.Add(new Case { Name = "scope.timer-made-while-ending-is-reported", Run = ScopeCases.TimerMadeWhileEndingIsReported });
            list.Add(new Case { Name = "scope.impact-timer-is-reported", Run = ContactCases.ImpactTimerIsReported });
            list.Add(new Case { Name = "scope.timer-ended-by-itself", Run = ScopeCases.TimerEndedByItself });
            list.Add(new Case { Name = "scope.timer-ended-later", Run = ScopeCases.TimerEndedLater });
            list.Add(new Case { Name = "scope.timer-that-ran", Run = ScopeCases.TimerThatRan });
            list.Add(new Case { Name = "scope.refused-every-once", Run = ScopeCases.RefusedEveryOnce });
            list.Add(new Case { Name = "scope.buff-ended-as-applied-is-quiet", Run = BuffCases.EndedAsAppliedIsQuiet });
            list.Add(new Case { Name = "scope.area-ended-as-added-is-quiet", Run = AreaCases.EndedAsAddedIsQuiet });
            list.Add(new Case { Name = "scope.expire-timer-is-reported", Run = ScopeCases.ExpireTimerIsReported });
            list.Add(new Case { Name = "scope.pair-after-in-part-is-reported", Run = PairCases.PairAfterInPartIsReported });
            list.Add(new Case { Name = "scope.interact-ends-with-holder-then-scope", Run = PairCases.InteractEndsWithHolderThenScope });
        }

        /// <summary>Adds the cases for the full audit's doc fixes: OrderedMap and OrderedSet in a foreach, and the guide's forms to write instead.</summary>
        private static void AddAuditDocs(List<Case> list)
        {
            list.Add(new Case { Name = "collections.set-foreach-keeps-order", Run = AuditDocsCases.SetForeachKeepsOrder });
            list.Add(new Case { Name = "collections.set-foreach-change-throws", Run = AuditDocsCases.SetForeachChangeThrows });
            list.Add(new Case { Name = "collections.map-foreach-keeps-order", Run = AuditDocsCases.MapForeachKeepsOrder });
            list.Add(new Case { Name = "collections.map-foreach-change-throws", Run = AuditDocsCases.MapForeachChangeThrows });
            list.Add(new Case { Name = "collections.foreach-left-early", Run = AuditDocsCases.ForeachLeftEarly });
            list.Add(new Case { Name = "collections.linq", Run = AuditDocsCases.Linq });
            list.Add(new Case { Name = "forms.using-statement-in-loop", Run = AuditDocsCases.UsingStatementInLoop });
            list.Add(new Case { Name = "forms.property-pattern-on-null", Run = AuditDocsCases.PropertyPatternOnNull });
            list.Add(new Case { Name = "forms.local-function-before-switch", Run = AuditDocsCases.LocalFunctionBeforeSwitch });
            list.Add(new Case { Name = "forms.readonly-struct-in-list", Run = AuditDocsCases.ReadonlyStructInList });
            list.Add(new Case { Name = "forms.number-formats", Run = AuditDocsCases.NumberFormats });
            list.Add(new Case { Name = "forms.long-const-string-field", Run = AuditDocsCases.LongConstStringField });
        }

        /// <summary>Adds the cases for the full audit's fixes to core's lifecycle.</summary>
        private static void AddLifecycle(List<Case> list)
        {
            list.Add(new Case { Name = "lifecycle.units-the-game-makes-are-met", Run = LifecycleCases.UnitsTheGameMakesAreMet });
            list.Add(new Case { Name = "reentry.drop-inside-pick-up", Run = ReentryCases.DropInsidePickUp });
            list.Add(new Case { Name = "reentry.removed-inside-pick-up", Run = ReentryCases.RemovedInsidePickUp });
            list.Add(new Case { Name = "reentry.drop-while-removed", Run = ReentryCases.DropWhileRemoved });
            list.Add(new Case { Name = "reentry.removed-inside-drop", Run = ReentryCases.RemovedInsideDrop });
            list.Add(new Case { Name = "reentry.killed-while-removed", Run = ReentryCases.KilledWhileRemoved });
            list.Add(new Case { Name = "reentry.hurt-while-removed", Run = ReentryCases.HurtWhileRemoved });
            list.Add(new Case { Name = "reentry.removed-before-player-hears", Run = ReentryCases.RemovedBeforePlayerHears });
            list.Add(new Case { Name = "reentry.throwing-unit-constructor", Run = ReentryCases.ThrowingUnitConstructor });
            list.Add(new Case { Name = "reentry.throwing-item-constructor", Run = ReentryCases.ThrowingItemConstructor });
            list.Add(new Case { Name = "reentry.throwing-class-in-register-step", Run = ReentryCases.ThrowingClassInRegisterStep });
            list.Add(new Case { Name = "reentry.item-setters-after-game-removal", Run = ReentryCases.ItemSettersAfterGameRemoval });
            list.Add(new Case { Name = "reentry.unit-setters-after-game-removal", Run = ReentryCases.UnitSettersAfterGameRemoval });
            list.Add(new Case { Name = "reentry.killed-then-removed-reads-no-life", Run = ReentryCases.KilledThenRemovedReadsNoLife });
            list.Add(new Case { Name = "reentry.tint-clamps", Run = ReentryCases.TintClamps });
            list.Add(new Case { Name = "reentry.of-game-removed-unit", Run = ReentryCases.OfGameRemovedUnit });
            list.Add(new Case { Name = "reentry.progress-of-removed-hero", Run = ReentryCases.ProgressOfRemovedHero });
            list.Add(new Case { Name = "reentry.damage-on-immune-deals-nothing", Run = ReentryCases.DamageOnImmuneDealsNothing });
            list.Add(new Case { Name = "spell-buffs.package-code-hit-of-zero-gives-nothing", Run = SpellBuffCases.PackageCodeHitOfZeroGivesNothing });
            list.Add(new Case { Name = "buff-reentry.strongest-renewed-in-expire", Run = BuffReentryCases.StrongestRenewedInExpire });
            list.Add(new Case { Name = "buff-reentry.source-that-ended-reads-null", Run = BuffReentryCases.SourceThatEndedReadsNull });
            list.Add(new Case { Name = "buff-reentry.reapplied-by-death-stays", Run = BuffReentryCases.ReappliedByDeathStays });
            list.Add(new Case { Name = "buff-reentry.cleanse-inside-removal", Run = BuffReentryCases.CleanseInsideRemoval });
            list.Add(new Case { Name = "buff-reentry.applied-inside-removal", Run = BuffReentryCases.AppliedInsideRemoval });
            list.Add(new Case { Name = "buff-reentry.ended-buff-apply-refused", Run = BuffReentryCases.EndedBuffApplyRefused });
            list.Add(new Case { Name = "whole-game.game-end-refused", Run = WholeGameCases.GameEndRefused });
            list.Add(new Case { Name = "whole-game.player-end-refused", Run = WholeGameCases.PlayerEndRefused });
            list.Add(new Case { Name = "whole-game.sweep-after-removal", Run = WholeGameCases.SweepAfterRemoval });
            list.Add(new Case { Name = "whole-game.destructable-sweep-after-removal", Run = WholeGameCases.DestructableSweepAfterRemoval });
            list.Add(new Case { Name = "whole-game.ended-timers-leave", Run = WholeGameCases.EndedTimersLeave });
            list.Add(new Case { Name = "whole-game.ending-unit-not-tracked", Run = WholeGameCases.EndingUnitNotTracked });
            list.Add(new Case { Name = "whole-game.ending-listeners-ordered", Run = WholeGameCases.EndingListenersOrdered });
            list.Add(new Case { Name = "whole-game.death-watch-ends", Run = WholeGameCases.DeathWatchEnds });
            list.Add(new Case { Name = "whole-game.set-order-after-removals", Run = WholeGameCases.SetOrderAfterRemovals });
            list.Add(new Case { Name = "lifecycle.local-throw-keeps-sync", Run = LifecycleCases.LocalThrowKeepsSync });
            list.Add(new Case { Name = "lifecycle.death-respawn-outlives-corpse", Run = LifecycleCases.DeathRespawnOutlivesCorpse });
            list.Add(new Case { Name = "lifecycle.refresh-takes-new-duration", Run = LifecycleCases.RefreshTakesNewDuration });
            list.Add(new Case { Name = "lifecycle.pair-buff-belongs-to-unit", Run = LifecycleCases.PairBuffBelongsToUnit });
            list.Add(new Case { Name = "lifecycle.illusion-is-plain", Run = LifecycleCases.IllusionIsPlain });
            list.Add(new Case { Name = "lifecycle.kinds", Run = LifecycleCases.Kinds });
            list.Add(new Case { Name = "lifecycle.shared-component-refused", Run = LifecycleCases.SharedComponentRefused });
            list.Add(new Case { Name = "lifecycle.buff-reapplied-to-itself-refused", Run = LifecycleCases.BuffReappliedToItselfRefused });
            list.Add(new Case { Name = "lifecycle.buff-on-other-unit-refused", Run = LifecycleCases.BuffOnOtherUnitRefused });
            list.Add(new Case { Name = "lifecycle.remove-others-component-refused", Run = LifecycleCases.RemoveOthersComponentRefused });
            list.Add(new Case { Name = "lifecycle.adopt-again-refused", Run = LifecycleCases.AdoptAgainRefused });
            list.Add(new Case { Name = "lifecycle.removed-hero-drop-makes-no-second", Run = LifecycleCases.RemovedHeroDropMakesNoSecond });
            list.Add(new Case { Name = "lifecycle.created-and-removed-enter-makes-no-second", Run = LifecycleCases.CreatedAndRemovedEnterMakesNoSecond });
            list.Add(new Case { Name = "lifecycle.hero-lowered", Run = LifecycleCases.HeroLowered });
            list.Add(new Case { Name = "lifecycle.helper-named-like-reaction", Run = LifecycleCases.HelperNamedLikeReaction });
            list.Add(new Case { Name = "lifecycle.hiding-method-is-no-reaction", Run = LifecycleCases.HidingMethodIsNoReaction });
            list.Add(new Case { Name = "lifecycle.unit-created-only-when-it-comes-in", Run = LifecycleCases.UnitCreatedOnlyWhenItComesIn });
            list.Add(new Case { Name = "lifecycle.ended-owner-runs-neither-created-nor-leave", Run = LifecycleCases.EndedOwnerRunsNeitherCreatedNorLeave });
            list.Add(new Case { Name = "lifecycle.buff-carrier-survives-morph", Run = LifecycleCases.BuffCarrierSurvivesMorph });
            list.Add(new Case { Name = "lifecycle.buff-applied-in-death-stays", Run = LifecycleCases.BuffAppliedInDeathStays });
            list.Add(new Case { Name = "lifecycle.create-of-unknown-type-names-it", Run = LifecycleCases.CreateOfUnknownTypeNamesIt });
        }

        /// <summary>Adds the debug mode's cases; they exist only in a development build, as the debug mode does.</summary>
        private static void AddDebug(List<Case> list)
        {
            // Every case here must be named debug.*: the release Lua test leaves those out of its count by that prefix.
#if DEBUG
            list.Add(new Case { Name = "debug.camera.angle-under-the-ground-is-said", Run = SimulationInputCases.CameraAngleUnderTheGroundIsSaid });
            list.Add(new Case { Name = "debug.channel-order.wrong-kind-is-said", Run = ChannelOrderCases.WrongKindOfOrderIsSaid });
            list.Add(new Case { Name = "debug.channel-order.unknown-kind-is-quiet", Run = ChannelOrderCases.UnknownKindIsQuiet });
            list.Add(new Case { Name = "debug.melee.lone-player-is-held-every-way", Run = MeleeCases.LonePlayerIsHeldEveryWay });
            list.Add(new Case { Name = "debug.clock.halt", Run = ClockCases.Halt });
            list.Add(new Case { Name = "debug.clock.step-advances", Run = ClockCases.StepAdvances });
            list.Add(new Case { Name = "debug.clock.speed", Run = ClockCases.Speed });
            list.Add(new Case { Name = "debug.clock.no-jump", Run = ClockCases.NoJump });
            list.Add(new Case { Name = "debug.clock.timer-while-halted", Run = ClockCases.TimerWhileHalted });
            list.Add(new Case { Name = "debug.clock.halt-inside-timer", Run = ClockCases.HaltInsideTimer });
            list.Add(new Case { Name = "debug.clock.catchup", Run = ClockCases.Catchup });
            list.Add(new Case { Name = "debug.clock.halted-timer-ended-later-is-quiet", Run = ClockCases.HaltedTimerEndedLaterIsQuiet });
            list.Add(new Case { Name = "debug.clock.stepped-timer-ended-later-is-quiet", Run = ClockCases.SteppedTimerEndedLaterIsQuiet });
            list.Add(new Case { Name = "debug.clock.halted-timer-ended-as-made-is-reported", Run = ClockCases.HaltedTimerEndedAsMadeIsReported });
            list.Add(new Case { Name = "debug.session.off-at-start", Run = SessionCases.OffAtStart });
            list.Add(new Case { Name = "debug.actors.actor-before-added", Run = ActorCases.ActorBeforeAdded });
            list.Add(new Case { Name = "debug.session.toggle", Run = SessionCases.Toggle });
            list.Add(new Case { Name = "debug.session.error-halts", Run = SessionCases.ErrorHalts });
            list.Add(new Case { Name = "debug.leaks.scope-grows", Run = ToolsCases.ScopeGrows });
            list.Add(new Case { Name = "debug.leaks.scope-budget-raised", Run = ToolsCases.ScopeLeakBudgetRaised });
            list.Add(new Case { Name = "debug.leaks.held", Run = ToolsCases.HeldCounted });
            list.Add(new Case { Name = "debug.leaks.ended-pages-let-go", Run = ToolsCases.EndedPagesLetGo });
            list.Add(new Case { Name = "debug.leaks.ended-pages-let-go-while-type-reads", Run = ToolsCases.EndedPagesLetGoWhileTypeReads });
            list.Add(new Case { Name = "debug.leaks.removed-owned-units-let-go", Run = ToolsCases.RemovedOwnedUnitsLetGo });
            list.Add(new Case { Name = "debug.leaks.own-timers-not-counted", Run = ToolsCases.OwnTimersNotCounted });
            list.Add(new Case { Name = "debug.leaks.held-needs-two-canaries", Run = ToolsCases.HeldNeedsTwoCanaries });
            list.Add(new Case { Name = "debug.leaks.held-ended-after-a-canary", Run = ToolsCases.HeldEndedAfterACanary });
            list.Add(new Case { Name = "debug.leaks.held-names-what-hangs", Run = ToolsCases.HeldNamesWhatHangs });
            list.Add(new Case { Name = "debug.leaks.held-names-holder", Run = ToolsCases.HeldNamesHolder });
            list.Add(new Case { Name = "debug.leaks.held-names-closure-holder", Run = ToolsCases.HeldNamesClosureHolder });
            list.Add(new Case { Name = "debug.leaks.procgen-ground", Run = GrowingWorldCases.NoLeakReported });
            list.Add(new Case { Name = "debug.profile.timers-and-sections", Run = ToolsCases.ProfileTimersAndSections });
            list.Add(new Case { Name = "debug.profile.reactions", Run = ToolsCases.ProfileReactions });
            list.Add(new Case { Name = "debug.tools.map-command-wins", Run = ToolsCases.MapCommandWins });
            list.Add(new Case { Name = "debug.tools.map-command-in-scope", Run = ToolsCases.MapCommandInScope });
            list.Add(new Case { Name = "debug.tools.built-in-step-aside", Run = ToolsCases.BuiltInDebugCommandsStepAside });
            list.Add(new Case { Name = "debug.tools.cheats", Run = ToolsCases.Cheats });
            list.Add(new Case { Name = "debug.tools.cheats-on-the-selection", Run = ToolsCases.CheatsOnTheSelection });
            list.Add(new Case { Name = "debug.tools.sections", Run = ToolsCases.Sections });
            list.Add(new Case { Name = "debug.session.halt-holds", Run = SessionCases.HaltHolds });
            list.Add(new Case { Name = "debug.session.halt-holds-unknown-units", Run = InputReviewCases.HaltHoldsUnknownUnits });
            list.Add(new Case { Name = "debug.session.map-pause-during-halt", Run = InputReviewCases.MapPauseDuringHalt });
            list.Add(new Case { Name = "debug.session.repeat-at-debug-speed", Run = InputReviewCases.RepeatAtDebugSpeed });
            list.Add(new Case { Name = "debug.session.debug-input-is-its-own", Run = InputReviewCases.DebugInputIsItsOwn });
            list.Add(new Case { Name = "debug.abilities.level-out-of-range-reported", Run = UnitAbilityCases.LevelOutOfRangeReported });
            list.Add(new Case { Name = "debug.spells.refuse-late-reported", Run = SpellCases.RefuseLateReported });
            list.Add(new Case { Name = "debug.spells.cooldown-of-missing-reported", Run = SpellCases.CooldownOfMissingReported });
            list.Add(new Case { Name = "debug.hold.ended-holder-reported", Run = HoldCases.EndedHolderReported });
            list.Add(new Case { Name = "debug.dummy.level-reported", Run = DummyCases.LevelReported });
            list.Add(new Case { Name = "debug.dummy.ended-scope-reported", Run = DummyCases.EndedScopeReported });
            list.Add(new Case { Name = "debug.dummy.research-reported", Run = DummyCases.ResearchReported });
            list.Add(new Case { Name = "debug.dummy.self-only-reported", Run = DummyCases.SelfOnlyReported });
            list.Add(new Case { Name = "debug.dummy.nested-reported", Run = DummyCases.NestedReported });
            list.Add(new Case { Name = "debug.dummy.no-order-reported", Run = DummyCases.NoOrderReported });
            list.Add(new Case { Name = "debug.item.carry-not-carried-reported", Run = CarryCases.NotCarriedReported });
#endif
        }

        /// <summary>Adds the debug mode's cases, continued; they exist only in a development build, as the debug mode does.</summary>
        private static void AddDebug2(List<Case> list)
        {
            // Every case here must be named debug.*: the release Lua test leaves those out of its count by that prefix.
#if DEBUG
            list.Add(new Case { Name = "debug.realtime.now-early-reported", Run = RealTimeCases.NowEarlyReported });
            list.Add(new Case { Name = "debug.chat.debug-name-reported", Run = ChatCases.DebugNameReported });
            list.Add(new Case { Name = "debug.session.halt-free", Run = SessionCases.HaltFree });
            list.Add(new Case { Name = "debug.session.map-paused-stays", Run = SessionCases.MapPausedStays });
            list.Add(new Case { Name = "debug.session.new-unit-held", Run = SessionCases.NewUnitHeld });
            list.Add(new Case { Name = "debug.session.step-free", Run = SessionCases.StepFree });
            list.Add(new Case { Name = "debug.fake.after-from-a-wake", Run = FakeGameCases.DebugAfterFromAWake });
            list.Add(new Case { Name = "debug.session.step-held", Run = SessionCases.StepHeld });
            list.Add(new Case { Name = "debug.session.step-dropped", Run = SessionCases.StepDropped });
            list.Add(new Case { Name = "debug.session.resume-mid-step", Run = SessionCases.ResumeMidStep });
            list.Add(new Case { Name = "debug.session.speeds", Run = SessionCases.Speeds });
            list.Add(new Case { Name = "debug.session.step-count", Run = SessionCases.StepCount });
            list.Add(new Case { Name = "debug.session.off-restores", Run = SessionCases.OffRestores });
            list.Add(new Case { Name = "debug.session.select", Run = SessionCases.Select });
            list.Add(new Case { Name = "debug.session.select-next", Run = SessionCases.SelectNext });
            list.Add(new Case { Name = "debug.session.select-nothing", Run = SessionCases.SelectNothing });
            list.Add(new Case { Name = "debug.session.facade", Run = SessionCases.Facade });
            list.Add(new Case { Name = "debug.session.halt-from-code-turns-on", Run = SessionCases.HaltFromCodeTurnsOn });
            list.Add(new Case { Name = "debug.session.held-h-toggles-once", Run = SessionCases.HeldHTogglesOnce });
            list.Add(new Case { Name = "debug.session.held-unit-removed", Run = SessionCases.HeldUnitRemoved });
            list.Add(new Case { Name = "debug.session.breakpoint-escapes", Run = SessionCases.BreakpointEscapes });
            list.Add(new Case { Name = "debug.session.right-ctrl-selects", Run = SessionCases.RightCtrlSelects });
            list.Add(new Case { Name = "debug.session.step-bare", Run = SessionCases.StepBare });
            list.Add(new Case { Name = "debug.session.speed-bare", Run = SessionCases.SpeedBare });
            list.Add(new Case { Name = "debug.session.ended-selected-reads-null", Run = SessionCases.EndedSelectedReadsNull });
            list.Add(new Case { Name = "debug.panel.status", Run = PanelCases.Status });
            list.Add(new Case { Name = "debug.panel.unit", Run = PanelCases.SelectedUnit });
            list.Add(new Case { Name = "debug.panel.numbers", Run = PanelCases.Numbers });
            list.Add(new Case { Name = "debug.panel.cap", Run = PanelCases.Cap });
            list.Add(new Case { Name = "debug.panel.throwing-shown", Run = PanelCases.ThrowingShown });
            list.Add(new Case { Name = "debug.panel.refresh", Run = PanelCases.Refresh });
            list.Add(new Case { Name = "debug.panel.ended", Run = PanelCases.Ended });
            list.Add(new Case { Name = "debug.panel.off", Run = PanelCases.Off });
            list.Add(new Case { Name = "debug.panel.reuse", Run = PanelCases.Reuse });
            list.Add(new Case { Name = "debug.panel.stats", Run = PanelCases.Stats });
            list.Add(new Case { Name = "debug.panel.free-halt-follows", Run = PanelCases.FreeHaltFollows });
            list.Add(new Case { Name = "debug.interactions.candidates-no-tracking", Run = DebugViewCases.CandidatesNoTracking });
            list.Add(new Case { Name = "debug.interactions.lines", Run = DebugViewCases.Lines });
            list.Add(new Case { Name = "debug.interactions.paired-by", Run = DebugViewCases.PairedBy });
            list.Add(new Case { Name = "debug.interactions.draw", Run = DebugViewCases.Draw });
            list.Add(new Case { Name = "debug.interactions.pair-limit", Run = DebugViewCases.PairLimit });
            list.Add(new Case { Name = "debug.interactions.gizmo-ends", Run = DebugViewCases.GizmoEnds });
            list.Add(new Case { Name = "debug.interactions.stats", Run = DebugViewCases.Stats });
            list.Add(new Case { Name = "debug.interactions.step-length", Run = DebugViewCases.StepLength });
            list.Add(new Case { Name = "debug.areas.lines", Run = AreasViewCases.Lines });
            list.Add(new Case { Name = "debug.areas.outlines", Run = AreasViewCases.Outlines });
            list.Add(new Case { Name = "debug.areas.not-in-any", Run = AreasViewCases.NotInAny });
            list.Add(new Case { Name = "debug.areas.region", Run = AreasViewCases.Region });
            list.Add(new Case { Name = "debug.areas.no-tracker", Run = AreasViewCases.NoTracker });
            list.Add(new Case { Name = "debug.areas.registered", Run = AreasViewCases.Registered });
            list.Add(new Case { Name = "debug.areas.stay-not-inside-reported", Run = AreaCases.StayNotInsideReported });
            list.Add(new Case { Name = "debug.physics.lines", Run = PhysicsViewCases.Lines });
            list.Add(new Case { Name = "debug.physics.stats", Run = PhysicsViewCases.Stats });
#endif
        }

        /// <summary>Adds the interactions package's cases.</summary>
        private static void AddInteractions(List<Case> list)
        {
            list.Add(new Case { Name = "interactions.grid.cells", Run = InteractionsGridCases.Cells });
            list.Add(new Case { Name = "interactions.grid.move", Run = InteractionsGridCases.Move });
            list.Add(new Case { Name = "interactions.grid.collect", Run = InteractionsGridCases.Collect });
            list.Add(new Case { Name = "interactions.grid.edge", Run = InteractionsGridCases.Edge });
            list.Add(new Case { Name = "interactions.grid.lazy", Run = InteractionsGridCases.Lazy });
            list.Add(new Case { Name = "interactions.grid.remove", Run = InteractionsGridCases.Remove });
            list.Add(new Case { Name = "interactions.grid.settings", Run = InteractionsGridCases.Settings });
            list.Add(new Case { Name = "interactions.grid.settings-locked", Run = InteractionsGridCases.SettingsLocked });
            list.Add(new Case { Name = "interactions.grid.reset", Run = InteractionsGridCases.Reset });
            list.Add(new Case { Name = "interactions.grid.settings-checked", Run = InteractionsGridCases.SettingsChecked });
            list.Add(new Case { Name = "interactions.gizmo.create", Run = GizmoCases.Create });
            list.Add(new Case { Name = "interactions.gizmo.tick", Run = GizmoCases.Tick });
            list.Add(new Case { Name = "interactions.gizmo.tick-rounding", Run = GizmoCases.TickRounding });
            list.Add(new Case { Name = "interactions.gizmo.no-tick", Run = GizmoCases.NoTick });
            list.Add(new Case { Name = "interactions.gizmo.move", Run = GizmoCases.Move });
            list.Add(new Case { Name = "interactions.gizmo.ends-with-owner", Run = GizmoCases.EndsWithOwner });
            list.Add(new Case { Name = "interactions.gizmo.leave-in-grid", Run = GizmoCases.LeaveInGrid });
            list.Add(new Case { Name = "interactions.gizmo.cycle-stops", Run = GizmoCases.CycleStops });
            list.Add(new Case { Name = "interactions.gizmo.end-in-tick", Run = GizmoCases.EndInTick });
            list.Add(new Case { Name = "interactions.gizmo.made-in-tick", Run = GizmoCases.MadeInTick });
            list.Add(new Case { Name = "interactions.gizmo.long-tick", Run = GizmoCases.LongTick });
            list.Add(new Case { Name = "interactions.gizmo.cycle-lists", Run = GizmoCases.CycleLists });
            list.Add(new Case { Name = "interactions.gizmo.throwing-tick", Run = GizmoCases.ThrowingTick });
            list.Add(new Case { Name = "interactions.gizmo.throwing-reactions", Run = GizmoCases.ThrowingReactions });
            list.Add(new Case { Name = "interactions.gizmo.shadowed-fields", Run = GizmoCases.ShadowedFields });
            list.Add(new Case { Name = "interactions.gizmo.components", Run = GizmoCases.Components });
            list.Add(new Case { Name = "interactions.gizmo.add-later", Run = GizmoCases.AddLater });
            list.Add(new Case { Name = "interactions.cycle.before-gizmos", Run = GizmoCases.BeforeGizmos });
            list.Add(new Case { Name = "interactions.cycle.awake", Run = GizmoCases.Awake });
            list.Add(new Case { Name = "interactions.tracking.only-when-asked", Run = TrackingCases.OnlyWhenAsked });
            list.Add(new Case { Name = "interactions.tracking.units-filled", Run = TrackingCases.UnitsFilled });
            list.Add(new Case { Name = "interactions.tracking.kinds-from-types", Run = TrackingCases.KindsFromTypes });
            list.Add(new Case { Name = "interactions.tracking.no-place-class", Run = TrackingCases.NoPlaceClass });
            list.Add(new Case { Name = "interactions.tracking.cell-check-spread", Run = TrackingCases.CellCheckSpread });
            list.Add(new Case { Name = "interactions.tracking.cell-check-counts", Run = TrackingCases.CellCheckCounts });
            list.Add(new Case { Name = "interactions.tracking.cell-check-after-ending", Run = TrackingCases.CellCheckAfterEnding });
            list.Add(new Case { Name = "interactions.tracking.no-place", Run = TrackingCases.NoPlace });
            list.Add(new Case { Name = "interactions.tracking.revived", Run = TrackingCases.Revived });
            list.Add(new Case { Name = "interactions.tracking.items-filled", Run = TrackingCases.ItemsFilled });
            list.Add(new Case { Name = "interactions.tracking.destructables-filled", Run = TrackingCases.DestructablesFilled });
            list.Add(new Case { Name = "interactions.tracking.ending", Run = TrackingCases.Ending });
            list.Add(new Case { Name = "interactions.tracking.ending-unseen", Run = TrackingCases.EndingUnseen });
            list.Add(new Case { Name = "interactions.tracking.new-ground-item", Run = TrackingCases.NewGroundItem });
            list.Add(new Case { Name = "interactions.tracking.read-once", Run = TrackingCases.ReadOnce });
            list.Add(new Case { Name = "interactions.tracking.moved", Run = TrackingCases.Moved });
            list.Add(new Case { Name = "interactions.tracking.read-outside-step", Run = TrackingCases.ReadOutsideStep });
            list.Add(new Case { Name = "interactions.tracking.gizmo-place", Run = TrackingCases.GizmoPlace });
            list.Add(new Case { Name = "interactions.tracking.first-use-items", Run = TrackingCases.FirstUseItems });
            list.Add(new Case { Name = "interactions.tracking.first-use-units", Run = TrackingCases.FirstUseUnits });
            list.Add(new Case { Name = "interactions.tracking.install-again", Run = TrackingCases.InstallAgain });
            list.Add(new Case { Name = "interactions.tracking.unit-read", Run = TrackingCases.UnitRead });
            list.Add(new Case { Name = "interactions.tracking.cell-check-fails", Run = TrackingCases.CellCheckFails });
            list.Add(new Case { Name = "interactions.find.in-range", Run = FindCases.InRange });
            list.Add(new Case { Name = "interactions.find.kinds", Run = FindCases.Kinds });
            list.Add(new Case { Name = "interactions.find.no-place-class", Run = FindCases.NoPlaceClass });
            list.Add(new Case { Name = "interactions.find.filter", Run = FindCases.Filter });
            list.Add(new Case { Name = "interactions.find.fills", Run = FindCases.Fills });
            list.Add(new Case { Name = "interactions.find.in-rect", Run = FindCases.InRect });
        }

        /// <summary>Adds the interactions package's cases.</summary>
        private static void AddInteractions2(List<Case> list)
        {
            list.Add(new Case { Name = "interactions.find.in-polygon", Run = FindCases.InPolygon });
            list.Add(new Case { Name = "interactions.find.along-line", Run = FindCases.AlongLine });
            list.Add(new Case { Name = "interactions.find.along-slanted-line", Run = FindCases.AlongSlantedLine });
            list.Add(new Case { Name = "interactions.find.closest", Run = FindCases.Closest });
            list.Add(new Case { Name = "interactions.find.closest-n", Run = FindCases.ClosestN });
            list.Add(new Case { Name = "interactions.find.closest-tree", Run = FindCases.ClosestTree });
            list.Add(new Case { Name = "interactions.find.closest-tree-tracked", Run = FindCases.ClosestTreeTracked });
            list.Add(new Case { Name = "interactions.find.stale", Run = FindCases.Stale });
            list.Add(new Case { Name = "interactions.find.no-place", Run = FindCases.NoPlace });
            list.Add(new Case { Name = "interactions.find.order", Run = FindCases.Order });
            list.Add(new Case { Name = "interactions.find.inside-reaction", Run = FindCases.InsideReaction });
            list.Add(new Case { Name = "interactions.find.nested", Run = FindCases.Nested });
            list.Add(new Case { Name = "interactions.find.throwing", Run = FindCases.Throwing });
            list.Add(new Case { Name = "interactions.find.throwing-closest", Run = FindCases.ThrowingClosest });
            list.Add(new Case { Name = "interactions.find.edge", Run = FindCases.Edge });
            list.Add(new Case { Name = "interactions.find.local-tracked", Run = FindCases.LocalTracked });
            list.Add(new Case { Name = "interactions.find.local-cached", Run = FindCases.LocalCached });
            list.Add(new Case { Name = "interactions.find.local-untracked", Run = FindCases.LocalUntracked });
            list.Add(new Case { Name = "interactions.find.local-mixed", Run = FindCases.LocalMixed });
            list.Add(new Case { Name = "interactions.find.in-share-read", Run = FindCases.InShareRead });
            list.Add(new Case { Name = "interactions.interaction.meet-tick-part", Run = InteractionCases.MeetTickPart });
            list.Add(new Case { Name = "interactions.interaction.exact-range", Run = InteractionCases.ExactRange });
            list.Add(new Case { Name = "interactions.interaction.accepts", Run = InteractionCases.Accepts });
            list.Add(new Case { Name = "interactions.interaction.not-holder", Run = InteractionCases.NotHolder });
            list.Add(new Case { Name = "interactions.interaction.two-ways", Run = InteractionCases.TwoWays });
            list.Add(new Case { Name = "interactions.interaction.owned-by-buff", Run = InteractionCases.OwnedByBuff });
            list.Add(new Case { Name = "interactions.interaction.holder-ends", Run = InteractionCases.HolderEnds });
            list.Add(new Case { Name = "interactions.interaction.other-ends", Run = InteractionCases.OtherEnds });
            list.Add(new Case { Name = "interactions.interaction.holder-no-place", Run = InteractionCases.HolderNoPlace });
            list.Add(new Case { Name = "interactions.interaction.ends-in-meet", Run = InteractionCases.EndsInMeet });
            list.Add(new Case { Name = "interactions.interaction.ends-in-tick", Run = InteractionCases.EndsInTick });
            list.Add(new Case { Name = "interactions.interaction.other-ends-in-tick", Run = InteractionCases.OtherEndsInTick });
            list.Add(new Case { Name = "interactions.interaction.interval", Run = InteractionCases.Interval });
            list.Add(new Case { Name = "interactions.interaction.paused-interaction", Run = InteractionCases.PausedInteraction });
            list.Add(new Case { Name = "interactions.interaction.error-reported", Run = InteractionCases.ErrorReported });
            list.Add(new Case { Name = "interactions.interaction.made-in-reaction", Run = InteractionCases.MadeInReaction });
            list.Add(new Case { Name = "interactions.interaction.pairs-view", Run = InteractionCases.PairsView });
            list.Add(new Case { Name = "interactions.interaction.interact-checks", Run = InteractionCases.InteractChecks });
            list.Add(new Case { Name = "interactions.interaction.interact-in-created", Run = InteractionCases.InteractInCreated });
            list.Add(new Case { Name = "interactions.interaction.item-holder", Run = InteractionCases.ItemHolder });
            list.Add(new Case { Name = "interactions.interaction.destructable-holder", Run = InteractionCases.DestructableHolder });
            list.Add(new Case { Name = "interactions.interaction.pause-in-reaction", Run = InteractionCases.PauseInReaction });
            list.Add(new Case { Name = "interactions.interaction.shadowed-fields", Run = InteractionCases.ShadowedFields });
            list.Add(new Case { Name = "interactions.interaction.inner-loops", Run = InteractionCases.InnerLoops });
            list.Add(new Case { Name = "interactions.interaction.guarded-reactions", Run = InteractionCases.GuardedReactions });
            list.Add(new Case { Name = "interactions.interaction.check-fails", Run = InteractionCases.CheckFails });
            list.Add(new Case { Name = "interactions.interaction.other-kinds", Run = InteractionCases.OtherKinds });
            list.Add(new Case { Name = "interactions.interaction.spread-first-checks", Run = InteractionCases.SpreadFirstChecks });
            list.Add(new Case { Name = "interactions.interaction.corner-cells", Run = InteractionCases.CornerCells });
            list.Add(new Case { Name = "interactions.guard.turn", Run = GuardCases.Turn });
            list.Add(new Case { Name = "interactions.pair.wait", Run = PairCases.Wait });
            list.Add(new Case { Name = "interactions.pair.try-cooldown", Run = PairCases.TryCooldown });
            list.Add(new Case { Name = "interactions.pair.pause-resume", Run = PairCases.PauseResume });
            list.Add(new Case { Name = "interactions.pair.stop", Run = PairCases.Stop });
            list.Add(new Case { Name = "interactions.pair.data-and-since", Run = PairCases.DataAndSince });
            list.Add(new Case { Name = "interactions.pair.pair-owns", Run = PairCases.PairOwns });
            list.Add(new Case { Name = "interactions.regrow", Run = TreeCases.Regrows });
            list.Add(new Case { Name = "interactions.regrow-restored-early", Run = TreeCases.RegrowRestoredEarly });
        }

        /// <summary>Adds the physics package's cases.</summary>
        private static void AddPhysics(List<Case> list)
        {
            list.Add(new Case { Name = "physics.gravity-setting", Run = BallisticsCases.GravitySetting });
            list.Add(new Case { Name = "physics.install", Run = BallisticsCases.Install });
            list.Add(new Case { Name = "ballistics.velocity-hits", Run = BallisticsCases.VelocityHits });
            list.Add(new Case { Name = "ballistics.velocity-slanted", Run = BallisticsCases.VelocitySlanted });
            list.Add(new Case { Name = "ballistics.out-of-reach", Run = BallisticsCases.OutOfReach });
            list.Add(new Case { Name = "ballistics.speed-for-angle", Run = BallisticsCases.SpeedForAngle });
            list.Add(new Case { Name = "ballistics.above", Run = BallisticsCases.Above });
            list.Add(new Case { Name = "ballistics.speed-then-velocity", Run = BallisticsCases.SpeedThenVelocity });
            list.Add(new Case { Name = "ballistics.gravity-zero", Run = BallisticsCases.GravityZero });
            list.Add(new Case { Name = "ballistics.vertical", Run = BallisticsCases.Vertical });
            list.Add(new Case { Name = "flight.straight", Run = FlightCases.Straight });
            list.Add(new Case { Name = "flight.gravity", Run = FlightCases.Gravity });
            list.Add(new Case { Name = "flight.acceleration", Run = FlightCases.Acceleration });
            list.Add(new Case { Name = "flight.arc", Run = FlightCases.Arc });
            list.Add(new Case { Name = "flight.aim-unit", Run = FlightCases.AimUnit });
            list.Add(new Case { Name = "flight.aim-point-level", Run = FlightCases.AimPointLevel });
            list.Add(new Case { Name = "flight.follows-ground", Run = FlightCases.FollowsGround });
            list.Add(new Case { Name = "flight.duration", Run = FlightCases.Duration });
            list.Add(new Case { Name = "flight.max-distance", Run = FlightCases.MaxDistance });
            list.Add(new Case { Name = "flight.bounds", Run = FlightCases.Bounds });
            list.Add(new Case { Name = "flight.owner", Run = FlightCases.Ownership });
            list.Add(new Case { Name = "flight.facing", Run = FlightCases.Facing });
            list.Add(new Case { Name = "flight.fire-at-self", Run = FlightCases.FireAtSelf });
            list.Add(new Case { Name = "flight.effect", Run = FlightCases.Effects });
            list.Add(new Case { Name = "flight.made-at-launch", Run = FlightCases.MadeAtLaunch });
            list.Add(new Case { Name = "flight.gizmo-create", Run = FlightCases.GizmoCreate });
            list.Add(new Case { Name = "flight.end-mid-pass", Run = FlightCases.EndMidPass });
            list.Add(new Case { Name = "ground.stop", Run = GroundCases.Stop });
            list.Add(new Case { Name = "ground.bounce", Run = GroundCases.Bounce });
            list.Add(new Case { Name = "ground.slide-rest", Run = GroundCases.SlideRest });
            list.Add(new Case { Name = "ground.crest", Run = GroundCases.Crest });
            list.Add(new Case { Name = "ground.cliff", Run = GroundCases.Cliff });
            list.Add(new Case { Name = "ground.none", Run = GroundCases.None });
            list.Add(new Case { Name = "ground.reads", Run = GroundCases.Reads });
            list.Add(new Case { Name = "ground.water", Run = GroundCases.Water });
            list.Add(new Case { Name = "ground.bounce-settles", Run = GroundCases.BounceSettles });
            list.Add(new Case { Name = "ground.impact-velocity", Run = GroundCases.ImpactVelocity });
            list.Add(new Case { Name = "ground.wake-moved", Run = GroundCases.WakeMoved });
            list.Add(new Case { Name = "ground.fast-ridge", Run = GroundCases.FastRidge });
            list.Add(new Case { Name = "ground.cliff-roll", Run = GroundCases.CliffRoll });
            list.Add(new Case { Name = "ground.cliff-bounce", Run = GroundCases.CliffBounce });
            list.Add(new Case { Name = "ground.put-off", Run = GroundCases.PutOff });
            list.Add(new Case { Name = "ground.bounce-under-gravity", Run = GroundCases.BounceUnderGravity });
            list.Add(new Case { Name = "ground.bounce-friction", Run = GroundCases.BounceFriction });
            list.Add(new Case { Name = "ground.bounce-own-gravity", Run = GroundCases.BounceOwnGravity });
            list.Add(new Case { Name = "ground.bounce-no-gravity", Run = GroundCases.BounceNoGravity });
            list.Add(new Case { Name = "ground.cast-out-of-the-map", Run = GroundCases.CastOutOfTheMap });
            list.Add(new Case { Name = "homing.turn-rate", Run = ComponentCases.TurnRate });
        }

        /// <summary>Adds the physics package's cases.</summary>
        private static void AddPhysics2(List<Case> list)
        {
            list.Add(new Case { Name = "homing.circle", Run = ComponentCases.Circle });
            list.Add(new Case { Name = "homing.lost", Run = ComponentCases.Lost });
            list.Add(new Case { Name = "homing.fire-sets-target", Run = ComponentCases.FireSetsTarget });
            list.Add(new Case { Name = "homing.arc", Run = ComponentCases.Arc });
            list.Add(new Case { Name = "missiles.toss-lands-on-its-mark", Run = ComponentCases.TossLandsOnItsMark });
            list.Add(new Case { Name = "homing.at-target", Run = ComponentCases.AtTarget });
            list.Add(new Case { Name = "shadow.follows", Run = ComponentCases.ShadowFollows });
            list.Add(new Case { Name = "shadow.zero-size", Run = ComponentCases.ShadowZeroSize });
            list.Add(new Case { Name = "sound.follows", Run = ComponentCases.SoundFollows });
            list.Add(new Case { Name = "push.knockback", Run = PushCases.Knockback });
            list.Add(new Case { Name = "push.blocked", Run = PushCases.Blocked });
            list.Add(new Case { Name = "push.fast-into-line", Run = PushCases.FastIntoLine });
            list.Add(new Case { Name = "push.slide-along", Run = PushCases.SlideAlong });
            list.Add(new Case { Name = "push.tree", Run = PushCases.Tree });
            list.Add(new Case { Name = "push.lift-land", Run = PushCases.LiftLand });
            list.Add(new Case { Name = "push.flyer", Run = PushCases.Flyer });
            list.Add(new Case { Name = "push.overlap", Run = PushCases.Overlap });
            list.Add(new Case { Name = "push.friction-in-the-air", Run = PushCases.FrictionInTheAir });
            list.Add(new Case { Name = "push.ends-on-death", Run = PushCases.EndsOnDeath });
            list.Add(new Case { Name = "push.structure", Run = PushCases.Structure });
            list.Add(new Case { Name = "push.body", Run = PushCases.BodyDefaults });
            list.Add(new Case { Name = "push.order-kept", Run = PushCases.OrderKept });
            list.Add(new Case { Name = "push.cell", Run = PushCases.Cell });
            list.Add(new Case { Name = "push.zero", Run = PushCases.Zero });
            list.Add(new Case { Name = "push.reaction-order", Run = PushCases.ReactionOrder });
            list.Add(new Case { Name = "push.slide-along-x", Run = PushCases.SlideAlongX });
            list.Add(new Case { Name = "push.reentrant", Run = PushCases.Reentrant });
            list.Add(new Case { Name = "push.hover", Run = PushCases.Hover });
            list.Add(new Case { Name = "push.missile-made-in-slam", Run = PushCases.MissileMadeInSlam });
            list.Add(new Case { Name = "push.grounded-names", Run = PushCases.GroundedNames });
            list.Add(new Case { Name = "push.thrown-step", Run = PushCases.ThrownStep });
            list.Add(new Case { Name = "contact.stop", Run = ContactCases.Stop });
            list.Add(new Case { Name = "contact.can-hit", Run = ContactCases.CanHit });
            list.Add(new Case { Name = "contact.order", Run = ContactCases.Order });
            list.Add(new Case { Name = "contact.bounce", Run = ContactCases.Bounce });
            list.Add(new Case { Name = "contact.pass", Run = ContactCases.Pass });
            list.Add(new Case { Name = "contact.fast", Run = ContactCases.Fast });
            list.Add(new Case { Name = "contact.pushed-across", Run = ContactCases.PushedAcross });
            list.Add(new Case { Name = "contact.big-unit-grazed", Run = ContactCases.BigUnitGrazed });
            list.Add(new Case { Name = "contact.before-wall-and-ground", Run = ContactCases.BeforeWallAndGround });
            list.Add(new Case { Name = "contact.inside", Run = ContactCases.Inside });
            list.Add(new Case { Name = "contact.top", Run = ContactCases.Top });
            list.Add(new Case { Name = "contact.resting", Run = ContactCases.Resting });
            list.Add(new Case { Name = "contact.sized", Run = ContactCases.Sized });
            list.Add(new Case { Name = "contact.mass", Run = ContactCases.Mass });
            list.Add(new Case { Name = "contact.destructable", Run = ContactCases.DestructableHit });
            list.Add(new Case { Name = "contact.item", Run = ContactCases.ItemHit });
            list.Add(new Case { Name = "contact.no-source", Run = ContactCases.NoSource });
            list.Add(new Case { Name = "contact.end-in-reaction", Run = ContactCases.EndInReaction });
        }

        /// <summary>Adds the physics package's cases.</summary>
        private static void AddPhysics3(List<Case> list)
        {
            list.Add(new Case { Name = "contact.owner", Run = ContactCases.Ownership });
            list.Add(new Case { Name = "contact.none-costs-nothing", Run = ContactCases.NoneCostsNothing });
            list.Add(new Case { Name = "contact.dead-source", Run = ContactCases.DeadSource });
            list.Add(new Case { Name = "contact.settles-on-top", Run = ContactCases.SettlesOnTop });
            list.Add(new Case { Name = "contact.teleport", Run = ContactCases.Teleport });
            list.Add(new Case { Name = "missiles.meet-once", Run = MissileContactCases.MeetOnce });
            list.Add(new Case { Name = "missiles.own-outcomes", Run = MissileContactCases.OwnOutcomes });
            list.Add(new Case { Name = "missiles.mass", Run = MissileContactCases.Mass });
            list.Add(new Case { Name = "missiles.rest-then-pass", Run = MissileContactCases.RestThenPass });
            list.Add(new Case { Name = "missiles.sped-up", Run = MissileContactCases.SpedUp });
            list.Add(new Case { Name = "missiles.woken-frame", Run = MissileContactCases.WokenFrame });
            list.Add(new Case { Name = "missiles.none-side", Run = MissileContactCases.NoneSide });
            list.Add(new Case { Name = "missiles.rolling-meet", Run = MissileContactCases.RollingMeet });
            list.Add(new Case { Name = "missiles.bounce-none", Run = MissileContactCases.BounceNone });
            list.Add(new Case { Name = "wall.bounce", Run = WallCases.Bounce });
            list.Add(new Case { Name = "wall.slide", Run = WallCases.Slide });
            list.Add(new Case { Name = "wall.height", Run = WallCases.Height });
            list.Add(new Case { Name = "wall.fast", Run = WallCases.Fast });
            list.Add(new Case { Name = "wall.push", Run = WallCases.Push });
            list.Add(new Case { Name = "wall.checks", Run = WallCases.Checks });
            list.Add(new Case { Name = "wall.slide-under-gravity", Run = WallCases.SlideUnderGravity });
            list.Add(new Case { Name = "wall.slide-into-corner", Run = WallCases.SlideIntoCorner });
            list.Add(new Case { Name = "wall.wide-corners", Run = WallCases.WideCorners });
            list.Add(new Case { Name = "wall.goes", Run = WallCases.WallGoes });
            list.Add(new Case { Name = "wall.set", Run = WallCases.WallSet });
            list.Add(new Case { Name = "wall.slide-radius-zero", Run = WallCases.SlideRadiusZero });
            list.Add(new Case { Name = "wall.slide-radius-zero-far", Run = WallCases.SlideRadiusZeroFar });
            list.Add(new Case { Name = "wall.jumped-along", Run = WallCases.JumpedAlong });
            list.Add(new Case { Name = "wall.push-corner", Run = WallCases.PushCorner });
            list.Add(new Case { Name = "wall.push-on-wall", Run = WallCases.PushOnWall });
            list.Add(new Case { Name = "wall.push-glancing", Run = WallCases.PushGlancing });
            list.Add(new Case { Name = "deck.height", Run = DeckCases.Height });
            list.Add(new Case { Name = "deck.declared-bridge-class", Run = DeckCases.DeclaredBridgeClass });
            list.Add(new Case { Name = "deck.turned-scaled", Run = DeckCases.TurnedScaled });
            list.Add(new Case { Name = "deck.over-water", Run = DeckCases.OverWater });
            list.Add(new Case { Name = "deck.water-edge", Run = DeckCases.WaterEdge });
            list.Add(new Case { Name = "deck.under", Run = DeckCases.Under });
            list.Add(new Case { Name = "deck.unit-on", Run = DeckCases.UnitOn });
            list.Add(new Case { Name = "deck.push-rail", Run = DeckCases.PushRail });
            list.Add(new Case { Name = "deck.push-rail-body", Run = DeckCases.PushRailBody });
            list.Add(new Case { Name = "deck.push-ramp", Run = DeckCases.PushRamp });
            list.Add(new Case { Name = "deck.push-no-tunnel", Run = DeckCases.PushNoTunnel });
            list.Add(new Case { Name = "deck.push-no-tunnel-ramp", Run = DeckCases.PushNoTunnelRamp });
            list.Add(new Case { Name = "deck.dies", Run = DeckCases.Dies });
            list.Add(new Case { Name = "deck.restored", Run = DeckCases.Restored });
            list.Add(new Case { Name = "deck.not-a-cylinder", Run = DeckCases.NotACylinder });
            list.Add(new Case { Name = "deck.slope-normal", Run = DeckCases.SlopeNormal });
        }

        /// <summary>Adds the cases for the full audit's fixes to the interactions package.</summary>
        private static void AddAuditInteractions(List<Case> list)
        {
            list.Add(new Case { Name = "interactions.audit.held-end-newest-first", Run = AuditInteractionCases.HeldEndNewestFirst });
            list.Add(new Case { Name = "interactions.audit.teleport-together-stays-paired", Run = AuditInteractionCases.TeleportTogetherStaysPaired });
            list.Add(new Case { Name = "interactions.audit.teleport-together-keeps-stop", Run = AuditInteractionCases.TeleportTogetherKeepsStop });
            list.Add(new Case { Name = "interactions.audit.teleport-apart-parts", Run = AuditInteractionCases.TeleportApartParts });
            list.Add(new Case { Name = "interactions.audit.guide-fire-aura-spares-changed-owner", Run = AuditInteractionCases.GuideFireAuraSparesChangedOwner });
            list.Add(new Case { Name = "interactions.audit.recheck-off-keeps-pair", Run = AuditInteractionCases.RecheckOffKeepsPair });
            list.Add(new Case { Name = "interactions.audit.recheck-refusal-parts-and-meets-again", Run = AuditInteractionCases.RecheckRefusalPartsAndMeetsAgain });
            list.Add(new Case { Name = "interactions.audit.recheck-throwing-accepts-refuses", Run = AuditInteractionCases.RecheckThrowingAcceptsRefuses });
            list.Add(new Case { Name = "interactions.audit.recheck-parts-once-per-meet", Run = AuditInteractionCases.RecheckPartsOncePerMeet });
            list.Add(new Case { Name = "interactions.audit.gizmo-leave-has-no-place", Run = AuditInteractionCases.GizmoLeaveHasNoPlace });
            list.Add(new Case { Name = "interactions.audit.cell-check-removal-keeps-round", Run = AuditInteractionCases.CellCheckRemovalKeepsRound });
            list.Add(new Case { Name = "interactions.audit.destructable-holder-tracked-alone", Run = AuditInteractionCases.DestructableHolderTrackedAlone });
            list.Add(new Case { Name = "interactions.audit.item-holder-tracked-alone", Run = AuditInteractionCases.ItemHolderTrackedAlone });
            list.Add(new Case { Name = "interactions.audit.unit-holder-of-gizmos-tracked-alone", Run = AuditInteractionCases.UnitHolderOfGizmosTrackedAlone });
            list.Add(new Case { Name = "interactions.audit.carried-item-has-no-place", Run = AuditInteractionCases.CarriedItemHasNoPlace });
        }

        /// <summary>Adds the areas package's cases.</summary>
        private static void AddAreas(List<Case> list)
        {
            list.Add(new Case { Name = "areas.shapes.named", Run = AreaShapeCases.Named });
            list.Add(new Case { Name = "areas.shapes.unknown-name", Run = AreaShapeCases.UnknownName });
            list.Add(new Case { Name = "areas.shapes.circle", Run = AreaShapeCases.Circle });
            list.Add(new Case { Name = "areas.shapes.polygon", Run = AreaShapeCases.Polygon });
            list.Add(new Case { Name = "areas.shapes.of", Run = AreaShapeCases.Of });
            list.Add(new Case { Name = "areas.shapes.cells", Run = CellShapeCases.Contents });
            list.Add(new Case { Name = "areas.shapes.cells-as-rects", Run = CellShapeCases.GivenAsRects });
            list.Add(new Case { Name = "areas.shapes.cells-runs", Run = CellShapeCases.Runs });
            list.Add(new Case { Name = "areas.shapes.cells-refused", Run = CellShapeCases.Refused });
            list.Add(new Case { Name = "areas.shapes.not-installed", Run = AreaShapeCases.NotInstalled });
            list.Add(new Case { Name = "areas.shapes.wrong-length", Run = AreaShapeCases.WrongLength });
            list.Add(new Case { Name = "areas.area.enter-stay-leave", Run = AreaCases.EnterStayLeave });
            list.Add(new Case { Name = "areas.area.accepts", Run = AreaCases.Accepts });
            list.Add(new Case { Name = "areas.area.already-inside", Run = AreaCases.AlreadyInside });
            list.Add(new Case { Name = "areas.area.already-inside-edge", Run = AreaCases.AlreadyInsideEdge });
            list.Add(new Case { Name = "areas.area.sweep-and-event", Run = AreaCases.SweepAndEvent });
            list.Add(new Case { Name = "areas.area.death", Run = AreaCases.Death });
            list.Add(new Case { Name = "areas.area.removed", Run = AreaCases.Removed });
            list.Add(new Case { Name = "areas.area.area-ends", Run = AreaCases.AreaEnds });
            list.Add(new Case { Name = "areas.area.end-inside-enter", Run = AreaCases.EndInsideEnter });
            list.Add(new Case { Name = "areas.area.remove-inside-left", Run = AreaCases.RemoveInsideLeft });
            list.Add(new Case { Name = "areas.area.throwing", Run = AreaCases.Throwing });
            list.Add(new Case { Name = "areas.area.cells", Run = AreaCases.Cells });
            list.Add(new Case { Name = "areas.area.no-shape", Run = AreaCases.NoShape });
            list.Add(new Case { Name = "areas.area.region-before-install", Run = AreaCases.RegionBeforeInstall });
            list.Add(new Case { Name = "areas.area.fixed-once-added", Run = AreaCases.FixedOnceAdded });
            list.Add(new Case { Name = "areas.area.reads", Run = AreaCases.Reads });
            list.Add(new Case { Name = "areas.area.shared-timer", Run = AreaCases.SharedTimer });
            list.Add(new Case { Name = "areas.area.counts-from-first-unit", Run = AreaCases.CountsFromFirstUnit });
            list.Add(new Case { Name = "areas.area.hidden", Run = AreaCases.Hidden });
            list.Add(new Case { Name = "areas.area.hidden-then-gone", Run = AreaCases.HiddenThenGone });
            list.Add(new Case { Name = "areas.area.hidden-at-start", Run = AreaCases.HiddenAtStart });
            list.Add(new Case { Name = "areas.area.resurrected-reenters", Run = AreaCases.ResurrectedReenters });
            list.Add(new Case { Name = "areas.area.revive-not-twice", Run = AreaCases.ReviveNotTwice });
            list.Add(new Case { Name = "areas.area.corpse-removed", Run = AreaCases.CorpseRemoved });
            list.Add(new Case { Name = "areas.area.step-ends-both-areas", Run = AreaCases.StepEndsBothAreas });
            list.Add(new Case { Name = "areas.area.step-hands-over-and-restarts", Run = AreaCases.StepHandsOverAndRestarts });
            list.Add(new Case { Name = "areas.area.step-hands-over-and-keeps-running", Run = AreaCases.StepHandsOverAndKeepsRunning });
            list.Add(new Case { Name = "areas.area.step-leaves-and-reenters", Run = AreaCases.StepLeavesAndReenters });
            list.Add(new Case { Name = "areas.area.stay-ends-on-leaving", Run = AreaCases.StayEndsOnLeaving });
            list.Add(new Case { Name = "areas.area.stay-two-areas", Run = AreaCases.StayTwoAreas });
            list.Add(new Case { Name = "areas.area.stay-area-ends", Run = AreaCases.StayAreaEnds });
            list.Add(new Case { Name = "areas.area.stay-not-inside", Run = AreaCases.StayNotInside });
            list.Add(new Case { Name = "areas.area.created-once-when-area-enter-comes-first", Run = AreaCases.CreatedOnceWhenAreaEnterComesFirst });
            list.Add(new Case { Name = "areas.area.created-once-when-world-enter-comes-first", Run = AreaCases.CreatedOnceWhenWorldEnterComesFirst });
            list.Add(new Case { Name = "areas.area.created-not-run-for-units-not-entering", Run = AreaCases.CreatedNotRunForUnitsNotEntering });
        }

        /// <summary>Adds the cases for the full audit's fixes to areas and input.</summary>
        private static void AddAuditAreas(List<Case> list)
        {
            list.Add(new Case { Name = "audit.areas.fake-covers-as-the-game", Run = AuditAreaCases.FakeCoversAsTheGame });
            list.Add(new Case { Name = "audit.areas.fake-walks", Run = AuditAreaCases.FakeWalks });
            list.Add(new Case { Name = "audit.areas.small-circle", Run = AuditAreaCases.SmallCircle });
            list.Add(new Case { Name = "audit.areas.thin-polygon", Run = AuditAreaCases.ThinPolygon });
            list.Add(new Case { Name = "audit.areas.centre-cell-always", Run = AuditAreaCases.CentreCellAlways });
            list.Add(new Case { Name = "audit.areas.shared-edge", Run = AuditAreaCases.SharedEdge });
            list.Add(new Case { Name = "audit.areas.rect-rounded-out", Run = AuditAreaCases.RectRoundedOut });
            list.Add(new Case { Name = "audit.areas.shadowed-fields", Run = AuditAreaCases.ShadowedFields });
            list.Add(new Case { Name = "audit.areas.recheck-leaves-and-enters", Run = AuditAreaCases.RecheckLeavesAndEnters });
            list.Add(new Case { Name = "audit.areas.recheck-refused-at-entry", Run = AuditAreaCases.RecheckRefusedAtEntry });
            list.Add(new Case { Name = "audit.areas.recheck-off", Run = AuditAreaCases.RecheckOff });
            list.Add(new Case { Name = "audit.areas.recheck-forgets-leavers", Run = AuditAreaCases.RecheckForgetsLeavers });
            list.Add(new Case { Name = "audit.areas.recheck-ends-area", Run = AuditAreaCases.RecheckEndsArea });
            list.Add(new Case { Name = "audit.areas.corpse-checks-without-steps", Run = AuditAreaCases.CorpseChecksWithoutSteps });
            list.Add(new Case { Name = "audit.areas.no-tick-no-steps", Run = AuditAreaCases.NoTickNoSteps });
            list.Add(new Case { Name = "audit.areas.many-corpses", Run = AuditAreaCases.ManyCorpses });
            list.Add(new Case { Name = "audit.areas.left-while-ending", Run = AuditAreaCases.LeftWhileEnding });
            list.Add(new Case { Name = "audit.input.no-moves", Run = AuditInputCases.NoMoves });
            list.Add(new Case { Name = "audit.input.moves", Run = AuditInputCases.Moves });
            list.Add(new Case { Name = "audit.input.watchers-kept", Run = AuditInputCases.WatchersKept });
            list.Add(new Case { Name = "audit.input.watchers-changed-in-dispatch", Run = AuditInputCases.WatchersChangedInDispatch });
            list.Add(new Case { Name = "audit.input.camera-named-before-start", Run = AuditInputCases.CameraNamedBeforeStart });
        }

        /// <summary>Adds the order cases.</summary>
        private static void AddOrders(List<Case> list)
        {
            list.Add(new Case { Name = "orders.constants", Run = OrderCases.Constants });
            list.Add(new Case { Name = "orders.reactions-order", Run = OrderCases.ReactionsOrder });
            list.Add(new Case { Name = "orders.place-and-target", Run = OrderCases.PlaceAndTarget });
            list.Add(new Case { Name = "orders.inside-the-call", Run = OrderCases.InsideTheCall });
            list.Add(new Case { Name = "orders.games-own", Run = OrderCases.GamesOwn });
            list.Add(new Case { Name = "orders.undefend", Run = OrderCases.Undefend });
            list.Add(new Case { Name = "orders.undefend.afterUnpause", Run = OrderCases.UndefendAfterUnpause });
            list.Add(new Case { Name = "orders.only-when-wanted", Run = OrderCases.OnlyWhenWanted });
            list.Add(new Case { Name = "orders.nested", Run = OrderCases.Nested });
            list.Add(new Case { Name = "nesting.past-the-limit", Run = NestingCases.PastTheLimit });
            list.Add(new Case { Name = "nesting.at-the-limit", Run = NestingCases.AtTheLimit });
            list.Add(new Case { Name = "nesting.each-chain", Run = NestingCases.EachChain });
            list.Add(new Case { Name = "orders.last-three", Run = OrderCases.LastThree });
            list.Add(new Case { Name = "orders.repeat-takes-place", Run = OrderCases.RepeatTakesPlace });
            list.Add(new Case { Name = "orders.not-worth-it", Run = OrderCases.NotWorthIt });
            list.Add(new Case { Name = "orders.reissue", Run = OrderCases.Reissue });
            list.Add(new Case { Name = "orders.reissue-gone", Run = OrderCases.ReissueGone });
            list.Add(new Case { Name = "orders.target-let-go-when-ended", Run = OrderCases.TargetLetGoWhenEnded });
            list.Add(new Case { Name = "orders.spell-done", Run = OrderCases.SpellDone });
            list.Add(new Case { Name = "orders.potion-on-the-way", Run = OrderCases.PotionOnTheWay });
            list.Add(new Case { Name = "orders.after-stun", Run = OrderCases.AfterStun });
            list.Add(new Case { Name = "orders.after-idle-stun", Run = OrderCases.AfterIdleStun });
            list.Add(new Case { Name = "orders.after-stun-other", Run = OrderCases.AfterStunOther });
            list.Add(new Case { Name = "orders.current", Run = OrderCases.Current });
            list.Add(new Case { Name = "orders.cancel-gives-back", Run = OrderCases.CancelGivesBack });
            list.Add(new Case { Name = "orders.cancel-with-none", Run = OrderCases.CancelWithNone });
            list.Add(new Case { Name = "orders.cancel-and-replace", Run = OrderCases.CancelAndReplace });
            list.Add(new Case { Name = "orders.other-reactions-run", Run = OrderCases.OtherReactionsRun });
            list.Add(new Case { Name = "orders.removed-in-reaction", Run = OrderCases.RemovedInReaction });
            list.Add(new Case { Name = "orders.queued-cancel", Run = OrderCases.QueuedCancel });
            list.Add(new Case { Name = "orders.stop-then-refuse", Run = OrderCases.StopThenRefuse });
            list.Add(new Case { Name = "orders.build-then-refuse", Run = OrderCases.BuildThenRefuse });
            list.Add(new Case { Name = "orders.instant-then-refuse", Run = OrderCases.InstantThenRefuse });
            list.Add(new Case { Name = "orders.stop-in-reaction", Run = OrderCases.StopInReaction });
            list.Add(new Case { Name = "orders.cancel-and-stop", Run = OrderCases.CancelAndStop });
            list.Add(new Case { Name = "orders.target-given-back", Run = OrderCases.TargetGivenBack });
            list.Add(new Case { Name = "orders.patrol-under-way", Run = OrderCases.PatrolUnderWay });
            list.Add(new Case { Name = "orders.building", Run = OrderCases.Building });
            list.Add(new Case { Name = "orders.by-id", Run = OrderCases.ById });
            list.Add(new Case { Name = "orders.by-id-gone", Run = OrderCases.ByIdGone });
            list.Add(new Case { Name = "orders.name-of-id", Run = OrderCases.NameOfId });
            list.Add(new Case { Name = "orders.queued", Run = OrderCases.Queued });
            list.Add(new Case { Name = "orders.queued-gone", Run = OrderCases.QueuedGone });
            list.Add(new Case { Name = "orders.clear-queue", Run = OrderCases.ClearQueue });
        }

        /// <summary>Adds the input package's keyboard cases.</summary>
        private static void AddKeys(List<Case> list)
        {
            list.Add(new Case { Name = "input.keys.codes", Run = KeyCases.Codes });
            list.Add(new Case { Name = "input.keys.down-and-up", Run = KeyCases.DownAndUp });
            list.Add(new Case { Name = "input.keys.modifiers", Run = KeyCases.Modifiers });
            list.Add(new Case { Name = "input.keys.held-now", Run = KeyCases.HeldNow });
            list.Add(new Case { Name = "input.keys.unknown-code", Run = KeyCases.UnknownCode });
            list.Add(new Case { Name = "input.keys.before-install", Run = KeyCases.BeforeInstall });
            list.Add(new Case { Name = "input.keys.people-only", Run = KeyCases.PeopleOnly });
            list.Add(new Case { Name = "input.keys.order", Run = KeyCases.Order });
            list.Add(new Case { Name = "input.keys.once-per-press", Run = KeyCases.OncePerPress });
            list.Add(new Case { Name = "input.keys.long-gap", Run = KeyCases.LongGap });
            list.Add(new Case { Name = "input.keys.slow-first-repeat", Run = InputReviewCases.SlowFirstRepeat });
            list.Add(new Case { Name = "input.mouse.leaver-lets-go-of-buttons", Run = InputReviewCases.LeaverLetsGoOfButtons });
            list.Add(new Case { Name = "input.keys.modifier-repeat", Run = KeyCases.ModifierRepeat });
            list.Add(new Case { Name = "input.keys.changed-in-reaction", Run = KeyCases.ChangedInReaction });
            list.Add(new Case { Name = "input.keys.added-to-player-in-reaction", Run = KeyCases.AddedToPlayerInReaction });
            list.Add(new Case { Name = "input.keys.throwing", Run = KeyCases.Throwing });
            list.Add(new Case { Name = "input.keys.press-only", Run = KeyCases.PressOnly });
            list.Add(new Case { Name = "input.keys.let-go-unseen", Run = KeyCases.LetGoUnseen });
            list.Add(new Case { Name = "input.keys.sent-as-the-game-sends", Run = KeyCases.SentAsTheGameSends });
            list.Add(new Case { Name = "input.keys.still-held", Run = KeyCases.StillHeld });
            list.Add(new Case { Name = "input.keys.down-again", Run = KeyCases.DownAgain });
            list.Add(new Case { Name = "input.keys.repeat-after-send", Run = KeyCases.RepeatAfterSend });
            list.Add(new Case { Name = "input.keys.press-after-release", Run = KeyCases.PressAfterRelease });
            list.Add(new Case { Name = "input.keys.already-up", Run = KeyCases.AlreadyUp });
            list.Add(new Case { Name = "input.keys.modifier-let-go", Run = KeyCases.ModifierLetGo });
            list.Add(new Case { Name = "input.keys.left-player", Run = KeyCases.LeftPlayer });
            list.Add(new Case { Name = "input.keys.only-sender", Run = KeyCases.OnlySender });
            list.Add(new Case { Name = "input.keys.leaver-holds-nothing", Run = KeyCases.LeaverHoldsNothing });
        }

        /// <summary>Adds the input package's cases.</summary>
        private static void AddInput(List<Case> list)
        {
            list.Add(new Case { Name = "input.mouse.moved", Run = MouseCases.Moved });
            list.Add(new Case { Name = "input.mouse.track-moves", Run = MouseCases.TrackMoves });
            list.Add(new Case { Name = "input.mouse.track-moves-ended-in-the-move", Run = MouseCases.TrackMovesEndedInTheMove });
            list.Add(new Case { Name = "input.mouse.not-a-place", Run = MouseCases.NotAPlace });
            list.Add(new Case { Name = "input.mouse.corner-of-the-world", Run = MouseCases.CornerOfTheWorld });
            list.Add(new Case { Name = "input.mouse.first-not-a-place", Run = MouseCases.FirstNotAPlace });
            list.Add(new Case { Name = "input.mouse.buttons", Run = MouseCases.Buttons });
            list.Add(new Case { Name = "input.mouse.unknown-button", Run = MouseCases.UnknownButton });
            list.Add(new Case { Name = "input.mouse.order", Run = MouseCases.Order });
            list.Add(new Case { Name = "input.mouse.added-to-player-in-reaction", Run = MouseCases.AddedToPlayerInReaction });
            list.Add(new Case { Name = "input.mouse.only-written", Run = MouseCases.OnlyWritten });
            list.Add(new Case { Name = "input.mouse.throwing", Run = MouseCases.Throwing });
            list.Add(new Case { Name = "input.mouse.computer-and-left", Run = MouseCases.ComputerAndLeft });
            list.Add(new Case { Name = "input.mouse.no-mouse", Run = MouseCases.NoMouse });
            list.Add(new Case { Name = "input.mouse.per-slot", Run = MouseCases.PerSlot });
            list.Add(new Case { Name = "input.mouse.local", Run = MouseCases.Local });
            list.Add(new Case { Name = "input.mouse.local-unknown-focus", Run = MouseCases.LocalUnknownFocus });
            list.Add(new Case { Name = "input.mouse.setters", Run = MouseCases.Setters });
            list.Add(new Case { Name = "input.camera.reads", Run = CameraCases.Reads });
            list.Add(new Case { Name = "input.camera.changes", Run = CameraCases.Changes });
            list.Add(new Case { Name = "input.camera.cinematic", Run = CameraCases.CinematicCamera });
            list.Add(new Case { Name = "input.camera.named", Run = CameraCases.Named });
            list.Add(new Case { Name = "input.camera.unknown-camera", Run = CameraCases.UnknownCamera });
            list.Add(new Case { Name = "input.camera.wrong-data", Run = CameraCases.WrongData });
            list.Add(new Case { Name = "input.camera.not-installed", Run = CameraCases.NotInstalled });
            list.Add(new Case { Name = "input.camera.work-changes", Run = CameraWorkCases.Changes });
            list.Add(new Case { Name = "input.camera.shake", Run = CameraWorkCases.Shake });
            list.Add(new Case { Name = "input.camera.cinematic-work", Run = CameraWorkCases.CinematicCamera });
            list.Add(new Case { Name = "input.camera.created", Run = CameraWorkCases.Created });
            list.Add(new Case { Name = "input.camera.third-person", Run = CameraWorkCases.ThirdPerson });
            list.Add(new Case { Name = "input.camera.top-down", Run = CameraWorkCases.TopDown });
            list.Add(new Case { Name = "input.camera.keep", Run = CameraWorkCases.Keep });
            list.Add(new Case { Name = "input.camera.follow-paused", Run = CameraWorkCases.Paused });
        }

        /// <summary>Adds the terrain package's cases.</summary>
        private static void AddTerrain(List<Case> list)
        {
            list.Add(new Case { Name = "terrain.grid.pinned", Run = GridCases.Pinned });
            list.Add(new Case { Name = "terrain.grid.clamped", Run = GridCases.Clamped });
            list.Add(new Case { Name = "terrain.grid.wrong-length", Run = GridCases.WrongLength });
            list.Add(new Case { Name = "terrain.grid.not-installed", Run = GridCases.NotInstalled });
            list.Add(new Case { Name = "terrain.grid.playable", Run = GridCases.Playable });
            list.Add(new Case { Name = "terrain.grid.blocks", Run = GridCases.Blocks });
            list.Add(new Case { Name = "terrain.grid.many-blocks", Run = GridCases.ManyBlocks });
            list.Add(new Case { Name = "terrain.grid.alphabet", Run = GridCases.Alphabet });
            list.Add(new Case { Name = "terrain.grid.span", Run = GridCases.Span });
            list.Add(new Case { Name = "terrain.height.corners", Run = HeightCases.Corners });
            list.Add(new Case { Name = "terrain.height.blend", Run = HeightCases.Blend });
            list.Add(new Case { Name = "terrain.height.clamped", Run = HeightCases.Clamped });
            list.Add(new Case { Name = "terrain.height.step", Run = HeightCases.Step });
            list.Add(new Case { Name = "terrain.height.cliff-blend", Run = HeightCases.CliffBlend });
            list.Add(new Case { Name = "terrain.height.ramp", Run = HeightCases.Ramp });
            list.Add(new Case { Name = "terrain.height.cliff-level", Run = HeightCases.CliffLevel });
            list.Add(new Case { Name = "terrain.height.normal-and-slope", Run = HeightCases.NormalAndSlope });
            list.Add(new Case { Name = "terrain.height.not-a-number", Run = HeightCases.NotANumber });
            list.Add(new Case { Name = "terrain.height.vector-point", Run = HeightCases.VectorPoint });
            list.Add(new Case { Name = "terrain.height.not-installed", Run = HeightCases.NotInstalled });
            list.Add(new Case { Name = "terrain.pathing.flags", Run = PathingCases.Flags });
            list.Add(new Case { Name = "terrain.pathing.walkable-now", Run = PathingCases.WalkableNow });
            list.Add(new Case { Name = "terrain.pathing.filled-once", Run = PathingCases.FilledOnce });
            list.Add(new Case { Name = "terrain.pathing.partial-block", Run = PathingCases.PartialBlock });
            list.Add(new Case { Name = "terrain.pathing.refresh", Run = PathingCases.Refresh });
            list.Add(new Case { Name = "terrain.pathing.refresh-span", Run = PathingCases.RefreshSpan });
            list.Add(new Case { Name = "terrain.pathing.outside", Run = PathingCases.Outside });
            list.Add(new Case { Name = "terrain.pathing.not-a-number", Run = PathingCases.NotANumber });
            list.Add(new Case { Name = "terrain.pathing.can-stand", Run = PathingCases.CanStand });
            list.Add(new Case { Name = "terrain.pathing.can-stand-water", Run = PathingCases.CanStandWater });
            list.Add(new Case { Name = "terrain.pathing.local-height", Run = PathingCases.LocalHeight });
            list.Add(new Case { Name = "terrain.pathing.vector-point", Run = PathingCases.VectorPoint });
            list.Add(new Case { Name = "terrain.pathing.not-installed", Run = PathingCases.NotInstalled });
            list.Add(new Case { Name = "terrain.pathing.reinstall", Run = PathingCases.Reinstall });
            list.Add(new Case { Name = "terrain.raycast.hill-hit", Run = GroundRayCases.HillHit });
            list.Add(new Case { Name = "terrain.raycast.miss", Run = GroundRayCases.Miss });
            list.Add(new Case { Name = "terrain.raycast.cliff", Run = GroundRayCases.Cliff });
            list.Add(new Case { Name = "terrain.raycast.starts-under", Run = GroundRayCases.StartsUnder });
            list.Add(new Case { Name = "terrain.raycast.zero-length", Run = GroundRayCases.ZeroLength });
            list.Add(new Case { Name = "terrain.raycast.vertical", Run = GroundRayCases.Vertical });
            list.Add(new Case { Name = "terrain.raycast.leaves-map", Run = GroundRayCases.LeavesMap });
            list.Add(new Case { Name = "terrain.raycast.long-ray", Run = GroundRayCases.LongRay });
            list.Add(new Case { Name = "terrain.raycast.not-finite", Run = GroundRayCases.NotFinite });
            list.Add(new Case { Name = "terrain.raycast.hit-values", Run = GroundRayCases.HitValues });
            list.Add(new Case { Name = "terrain.change.raise-height", Run = ChangeCases.RaiseHeight });
            list.Add(new Case { Name = "terrain.change.raises-add", Run = ChangeCases.RaisesAdd });
            list.Add(new Case { Name = "terrain.change.raise-raycast", Run = ChangeCases.RaiseRaycast });
            list.Add(new Case { Name = "terrain.change.raise-refused", Run = ChangeCases.RaiseRefused });
            list.Add(new Case { Name = "terrain.change.look-only", Run = ChangeCases.LookOnly });
            list.Add(new Case { Name = "terrain.change.block", Run = ChangeCases.Block });
            list.Add(new Case { Name = "terrain.change.pathing-newest-wins", Run = ChangeCases.PathingNewestWins });
            list.Add(new Case { Name = "terrain.change.pathing-before", Run = ChangeCases.PathingBefore });
            list.Add(new Case { Name = "terrain.change.tiles", Run = ChangeCases.Tiles });
            list.Add(new Case { Name = "terrain.change.tile-outside-list", Run = ChangeCases.TileOutsideList });
            list.Add(new Case { Name = "terrain.change.blight", Run = ChangeCases.Blight });
            list.Add(new Case { Name = "terrain.change.cleanse-reported", Run = ChangeCases.CleanseReported });
            list.Add(new Case { Name = "terrain.change.blight-rect-touches-tiles", Run = ChangeCases.BlightRectTouchesTiles });
            list.Add(new Case { Name = "terrain.change.water-tint", Run = ChangeCases.WaterTint });
            list.Add(new Case { Name = "terrain.change.spread", Run = ChangeCases.Spread });
            list.Add(new Case { Name = "terrain.change.trail", Run = ChangeCases.Trail });
            list.Add(new Case { Name = "terrain.change.grid-raise", Run = GridChangeCases.Raise });
            list.Add(new Case { Name = "terrain.change.grid-raise-wide", Run = GridChangeCases.WideRaise });
            list.Add(new Case { Name = "terrain.change.grid-tiles", Run = GridChangeCases.Tiles });
            list.Add(new Case { Name = "terrain.change.grid-block", Run = GridChangeCases.Block });
            list.Add(new Case { Name = "terrain.change.grid-block-sparse", Run = GridChangeCases.SparseBlock });
            list.Add(new Case { Name = "terrain.change.grid-refused", Run = GridChangeCases.Refused });
            list.Add(new Case { Name = "terrain.change.grid-outside-and-copy", Run = GridChangeCases.OutsideAndCopy });
            list.Add(new Case { Name = "terrain.change.grid-quarters", Run = GridChangeCases.Quarters });
            list.Add(new Case { Name = "terrain.change.save-and-load", Run = ChangeCases.SaveAndLoad });
            list.Add(new Case { Name = "terrain.change.load-drops-later", Run = ChangeCases.LoadDropsLater });
            list.Add(new Case { Name = "terrain.change.load-reads-differ-by-machine", Run = ChangeCases.LoadReadsDifferByMachine });
            list.Add(new Case { Name = "terrain.change.load-waits-for-craters", Run = ChangeCases.LoadWaitsForCraters });
            list.Add(new Case { Name = "terrain.change.load-several-people-make-the-same-craters", Run = ChangeCases.LoadSeveralPeopleMakeTheSameCraters });
            list.Add(new Case { Name = "terrain.change.load-several-people-while-craters-wait", Run = ChangeCases.LoadSeveralPeopleWhileCratersWait });
            list.Add(new Case { Name = "terrain.change.load-with-a-computer-looks-at-the-ground", Run = ChangeCases.LoadWithAComputerLooksAtTheGround });
            list.Add(new Case { Name = "terrain.change.load-after-one-left-is-still-several", Run = ChangeCases.LoadAfterOneLeftIsStillSeveral });
            list.Add(new Case { Name = "terrain.change.look-keeps-the-pace", Run = ChangeCases.LookKeepsThePace });
            list.Add(new Case { Name = "terrain.change.load-on-other-ground", Run = ChangeCases.LoadOnOtherGround });
            list.Add(new Case { Name = "terrain.change.load-after-map-change", Run = ChangeCases.LoadAfterMapChange });
            list.Add(new Case { Name = "terrain.change.hundred-cycles", Run = ChangeCases.HundredCycles });
            list.Add(new Case { Name = "terrain.change.grid-save-and-load", Run = GridChangeCases.SaveAndLoad });
            list.Add(new Case { Name = "terrain.raycast.not-installed", Run = GroundRayCases.NotInstalled });
            list.Add(new Case { Name = "terrain.raycast.miss-makes-nothing", Run = MissCases.GroundMissMakesNothing });
        }

        /// <summary>Adds the cases for the full audit's fixes to the maths and terrain packages.</summary>
        private static void AddAuditMaths(List<Case> list)
        {
            list.Add(new Case { Name = "maths.bounce.circle-exact", Run = BounceCases.CircleExact });
            list.Add(new Case { Name = "maths.bounce.bounds-exact", Run = BounceCases.BoundsExact });
            list.Add(new Case { Name = "maths.bounce.polygon-exact", Run = BounceCases.PolygonExact });
            list.Add(new Case { Name = "maths.bounce.wall-exact", Run = BounceCases.WallExact });
            list.Add(new Case { Name = "maths.bounce.circle-sweep", Run = BounceCases.CircleSweep });
            list.Add(new Case { Name = "maths.bounce.bounds-sweep", Run = BounceCases.BoundsSweep });
            list.Add(new Case { Name = "maths.bounce.polygon-sweep", Run = BounceCases.PolygonSweep });
            list.Add(new Case { Name = "maths.bounce.wall-sweep", Run = BounceCases.WallSweep });
            list.Add(new Case { Name = "maths.bounce.room", Run = BounceCases.Room });
            list.Add(new Case { Name = "maths.bounce.notch", Run = BounceCases.Notch });
            list.Add(new Case { Name = "maths.bounce.slide-bounds", Run = BounceCases.SlideBounds });
            list.Add(new Case { Name = "maths.bounce.slide-polygon", Run = BounceCases.SlidePolygon });
            list.Add(new Case { Name = "maths.bounce.into-from-surface", Run = BounceCases.IntoFromSurface });
            list.Add(new Case { Name = "maths.bounce.slide-under-gravity", Run = BounceCases.SlideUnderGravity });
            list.Add(new Case { Name = "maths.raycast.corners-found", Run = CornerRayCases.Found });
            list.Add(new Case { Name = "maths.raycast.through-corners", Run = CornerRayCases.ThroughCorners });
            list.Add(new Case { Name = "maths.shapes.polygon-far", Run = FarPolygonCases.AreaAndCenter });
            list.Add(new Case { Name = "terrain.raycast.past-the-edge", Run = GroundClipCases.PastTheEdge });
            list.Add(new Case { Name = "terrain.raycast.long-ray-clipped", Run = GroundClipCases.LongRayClipped });
            list.Add(new Case { Name = "terrain.raycast.flat-under-start", Run = GroundClipCases.FlatUnderStart });
            list.Add(new Case { Name = "terrain.starting-pathing.every-cell", Run = StartingPathingCases.EveryCell });
            list.Add(new Case { Name = "terrain.starting-pathing.outside", Run = StartingPathingCases.Outside });
            list.Add(new Case { Name = "terrain.starting-pathing.not-kept", Run = StartingPathingCases.NotKept });
            list.Add(new Case { Name = "terrain.pathing.every-cell", Run = PackedPathingCases.EveryCell });
            list.Add(new Case { Name = "terrain.pathing.full-grid-memory", Run = PackedPathingCases.FullGridMemory });
            list.Add(new Case { Name = "pathing.squares", Run = PathCases.Squares });
            list.Add(new Case { Name = "pathing.fit-asks-the-game", Run = PathCases.FitAsksTheGame });
            list.Add(new Case { Name = "pathing.open", Run = PathCases.Open });
            list.Add(new Case { Name = "pathing.gap-by-size", Run = PathCases.GapBySize });
            list.Add(new Case { Name = "pathing.around-a-wall", Run = PathCases.AroundAWall });
            list.Add(new Case { Name = "pathing.no-corner-cutting", Run = PathCases.NoCornerCutting });
            list.Add(new Case { Name = "pathing.target-blocked", Run = PathCases.TargetBlocked });
            list.Add(new Case { Name = "pathing.items-and-refresh", Run = PathCases.ItemsAndRefresh });
            list.Add(new Case { Name = "pathing.movements", Run = PathCases.Movements });
            list.Add(new Case { Name = "pathing.spots", Run = PathCases.Spots });
            list.Add(new Case { Name = "pathing.unit-calls", Run = PathCases.UnitCalls });
            list.Add(new Case { Name = "pathing.unit-leaves-itself-out", Run = PathCases.UnitLeavesItselfOut });
            list.Add(new Case { Name = "pathing.unit-types", Run = PathCases.UnitTypes });
            list.Add(new Case { Name = "pathing.game-deaths", Run = PathCases.GameDeaths });
            list.Add(new Case { Name = "pathing.moonwell-changes", Run = PathCases.MoonwellChanges });
            list.Add(new Case { Name = "pathing.walls", Run = PathCases.Walls });
            list.Add(new Case { Name = "pathing.cut-off-is-quick", Run = PathCases.CutOffIsQuick });
            list.Add(new Case { Name = "pathing.far-blocked", Run = PathCases.FarBlocked });
            list.Add(new Case { Name = "pathing.near-blocked", Run = PathCases.NearBlocked });
            list.Add(new Case { Name = "pathing.far-cut-off", Run = PathCases.FarCutOff });
            list.Add(new Case { Name = "pathing.through-places", Run = PathCases.ThroughPlaces });
            list.Add(new Case { Name = "pathing.through-blocked", Run = PathCases.ThroughBlocked });
            list.Add(new Case { Name = "pathing.through-one-place", Run = PathCases.ThroughOnePlace });
            list.Add(new Case { Name = "pathing.build.place", Run = BuildCases.Place });
            list.Add(new Case { Name = "pathing.build.buildings", Run = BuildCases.Buildings });
            list.Add(new Case { Name = "pathing.build.ground", Run = BuildCases.Ground });
            list.Add(new Case { Name = "pathing.build.trees", Run = BuildCases.Trees });
            list.Add(new Case { Name = "pathing.build.units", Run = BuildCases.Units });
            list.Add(new Case { Name = "pathing.build.blight", Run = BuildCases.Blight });
            list.Add(new Case { Name = "pathing.build.edge", Run = BuildCases.Edge });
            list.Add(new Case { Name = "pathing.build.mines", Run = BuildCases.Mines });
            list.Add(new Case { Name = "pathing.build.shapes", Run = BuildCases.Shapes });
            list.Add(new Case { Name = "pathing.build.spots", Run = BuildCases.Spots });
            list.Add(new Case { Name = "maths.actors.face-own-place", Run = FaceOwnPlaceCases.KeepsFacing });
            list.Add(new Case { Name = "terrain.bounce.flat", Run = GroundBounceCases.BounceFlat });
            list.Add(new Case { Name = "terrain.bounce.slope", Run = GroundBounceCases.BounceSlope });
            list.Add(new Case { Name = "terrain.bounce.roll-flat", Run = GroundBounceCases.RollFlat });
            list.Add(new Case { Name = "terrain.bounce.roll-slope", Run = GroundBounceCases.RollSlope });
            list.Add(new Case { Name = "terrain.bounce.into-from-ground", Run = GroundBounceCases.IntoFromGround });
            list.Add(new Case { Name = "terrain.bounce.roll-under-gravity", Run = GroundBounceCases.RollUnderGravity });
        }

        /// <summary>Adds the maths package's cases.</summary>
        private static void AddMaths(List<Case> list)
        {
            list.Add(new Case { Name = "maths.scalars.lerp", Run = ScalarCases.Lerp });
            list.Add(new Case { Name = "maths.scalars.inverse-lerp", Run = ScalarCases.InverseLerp });
            list.Add(new Case { Name = "maths.scalars.remap", Run = ScalarCases.Remap });
            list.Add(new Case { Name = "maths.scalars.clamp-and-wrap", Run = ScalarCases.ClampAndWrap });
            list.Add(new Case { Name = "maths.scalars.negative-zero-formats", Run = ScalarCases.NegativeZeroFormats });
            list.Add(new Case { Name = "maths.scalars.angle-of-negative-zero-formats", Run = ScalarCases.AngleOfNegativeZeroFormats });
            list.Add(new Case { Name = "maths.scalars.move-toward", Run = ScalarCases.MoveToward });
            list.Add(new Case { Name = "maths.scalars.sign-and-near", Run = ScalarCases.SignAndNear });
            list.Add(new Case { Name = "maths.scalars.near-grows", Run = ScalarCases.NearGrows });
            list.Add(new Case { Name = "maths.scalars.sqrt", Run = ScalarCases.Sqrt });
            list.Add(new Case { Name = "maths.scalars.distance-and-angle", Run = ScalarCases.DistanceAndAngle });
            list.Add(new Case { Name = "maths.scalars.polar", Run = ScalarCases.Polar });
            list.Add(new Case { Name = "maths.scalars.angles-normalize", Run = ScalarCases.AnglesNormalize });
            list.Add(new Case { Name = "maths.scalars.angles-difference", Run = ScalarCases.AnglesDifference });
            list.Add(new Case { Name = "maths.scalars.angles-lerp-and-move", Run = ScalarCases.AnglesLerpAndMove });
            list.Add(new Case { Name = "maths.scalars.angles-trig", Run = ScalarCases.AnglesTrig });
            list.Add(new Case { Name = "maths.vector2.basics", Run = Vector2Cases.Basics });
            list.Add(new Case { Name = "maths.vector2.angles", Run = Vector2Cases.Angles });
            list.Add(new Case { Name = "maths.vector2.direction-to", Run = Vector2Cases.DirectionTo });
            list.Add(new Case { Name = "maths.vector2.offset-and-rotate", Run = Vector2Cases.OffsetAndRotate });
            list.Add(new Case { Name = "maths.vector2.products", Run = Vector2Cases.Products });
            list.Add(new Case { Name = "maths.vector2.bounce-reflect-slide", Run = Vector2Cases.BounceReflectSlide });
            list.Add(new Case { Name = "maths.vector2.bounce-keeps-speed", Run = Vector2Cases.BounceKeepsSpeed });
            list.Add(new Case { Name = "maths.vector2.limits", Run = Vector2Cases.Limits });
            list.Add(new Case { Name = "maths.vector2.lerp", Run = Vector2Cases.Lerp });
            list.Add(new Case { Name = "maths.vector2.operators", Run = Vector2Cases.Operators });
            list.Add(new Case { Name = "maths.vector2.equality", Run = Vector2Cases.Equality });
            list.Add(new Case { Name = "maths.vector2.text", Run = Vector2Cases.Text });
            list.Add(new Case { Name = "maths.vector3.basics", Run = Vector3Cases.Basics });
            list.Add(new Case { Name = "maths.vector3.direction-to", Run = Vector3Cases.DirectionTo });
            list.Add(new Case { Name = "maths.vector3.yaw-pitch", Run = Vector3Cases.YawPitch });
            list.Add(new Case { Name = "maths.vector3.cross", Run = Vector3Cases.Cross });
            list.Add(new Case { Name = "maths.vector3.bounce", Run = Vector3Cases.Bounce });
            list.Add(new Case { Name = "maths.vector3.from-vector2", Run = Vector3Cases.FromVector2 });
            list.Add(new Case { Name = "maths.vector3.equality-and-text", Run = Vector3Cases.EqualityAndText });
            list.Add(new Case { Name = "maths.ease.ends", Run = Vector3Cases.EaseEnds });
            list.Add(new Case { Name = "maths.ease.middles", Run = Vector3Cases.EaseMiddles });
            list.Add(new Case { Name = "maths.ease.clamped-and-overshoot", Run = Vector3Cases.EaseClampedAndOvershoot });
            list.Add(new Case { Name = "maths.shapes.bounds-corners", Run = ShapeCases.BoundsCorners });
            list.Add(new Case { Name = "maths.shapes.bounds-contains", Run = ShapeCases.BoundsContains });
            list.Add(new Case { Name = "maths.shapes.bounds-intersects", Run = ShapeCases.BoundsIntersects });
            list.Add(new Case { Name = "maths.shapes.bounds-clamp-grow", Run = ShapeCases.BoundsClampGrow });
            list.Add(new Case { Name = "maths.shapes.polygon-contains", Run = ShapeCases.PolygonContains });
            list.Add(new Case { Name = "maths.shapes.polygon-area-center", Run = ShapeCases.PolygonAreaCenter });
            list.Add(new Case { Name = "maths.shapes.polygon-copies", Run = ShapeCases.PolygonCopies });
            list.Add(new Case { Name = "maths.shapes.polygon-too-few", Run = ShapeCases.PolygonTooFew });
            list.Add(new Case { Name = "maths.raycast.circle-hit", Run = RaycastCases.CircleHit });
            list.Add(new Case { Name = "maths.raycast.circle-miss", Run = RaycastCases.CircleMiss });
            list.Add(new Case { Name = "maths.raycast.circle-short", Run = RaycastCases.CircleShort });
            list.Add(new Case { Name = "maths.raycast.circle-inside", Run = RaycastCases.CircleInside });
            list.Add(new Case { Name = "maths.raycast.circle-zero-length", Run = RaycastCases.CircleZeroLength });
            list.Add(new Case { Name = "maths.raycast.segment-hit", Run = RaycastCases.SegmentHit });
            list.Add(new Case { Name = "maths.raycast.segment-parallel", Run = RaycastCases.SegmentParallel });
            list.Add(new Case { Name = "maths.raycast.bounds-hit", Run = RaycastCases.BoundsHit });
            list.Add(new Case { Name = "maths.raycast.polygon-hit", Run = RaycastCases.PolygonHit });
            list.Add(new Case { Name = "maths.raycast.polygon-first-edge", Run = RaycastCases.PolygonFirstEdge });
            list.Add(new Case { Name = "maths.raycast.ray-at", Run = RaycastCases.RayAt });
            list.Add(new Case { Name = "maths.raycast.circle-miss-long", Run = LongRayCases.CircleMissLong });
            list.Add(new Case { Name = "maths.raycast.circle-hit-long", Run = LongRayCases.CircleHitLong });
            list.Add(new Case { Name = "maths.raycast.circle-surface-long", Run = LongRayCases.CircleSurfaceLong });
            list.Add(new Case { Name = "maths.actors.position", Run = ActorMathsCases.Position });
            list.Add(new Case { Name = "maths.actors.place-and-move", Run = ActorMathsCases.PlaceAndMove });
            list.Add(new Case { Name = "maths.actors.vector-forms", Run = ActorMathsCases.VectorForms });
            list.Add(new Case { Name = "maths.actors.distance-and-angle", Run = ActorMathsCases.DistanceAndAngle });
            list.Add(new Case { Name = "maths.actors.face", Run = ActorMathsCases.Face });
            list.Add(new Case { Name = "maths.actors.effect-position", Run = ActorMathsCases.EffectPosition });
            list.Add(new Case { Name = "maths.actors.destructable", Run = ActorMathsCases.DestructableDistances });
            list.Add(new Case { Name = "maths.polygon.contains-floats", Run = ShapeCases.PolygonContainsFloats });
            list.Add(new Case { Name = "maths.polygon.outer-edge", Run = ShapeCases.PolygonOuterEdge });
            list.Add(new Case { Name = "maths.lua.shared-not-copied", Run = LuaShapeCases.SharedNotCopied });
            list.Add(new Case { Name = "maths.lua.out-pair", Run = LuaShapeCases.OutPair });
            list.Add(new Case { Name = "maths.lua.number-types", Run = LuaShapeCases.NumberTypes });
            list.Add(new Case { Name = "maths.lua.miss-makes-nothing", Run = MissCases.MissMakesNothing });
            list.Add(new Case { Name = "maths.raycast.ray-values", Run = MissCases.RayValues });
        }

        /// <summary>Adds the first cases: the harness, collections, errors, ownership, timers, hooks, actors and objects (Lua allows 200 locals in a function, and each case made here is one).</summary>
        private static void AddFirst(List<Case> list)
        {
            list.Add(new Case { Name = "harness.handles-are-keys", Run = HarnessCases.HandlesAreKeys });
            list.Add(new Case { Name = "harness.expect-fails", Run = HarnessCases.ExpectFails });
            list.Add(new Case { Name = "fake.removed-destructable-dies", Run = FakeGameCases.RemovedDestructableDies });
            list.Add(new Case { Name = "fake.damage-lowers-life", Run = FakeGameCases.DamageLowersLife });
            list.Add(new Case { Name = "fake.damage-kills", Run = FakeGameCases.DamageKills });
            list.Add(new Case { Name = "fake.damage-to-the-dead", Run = FakeGameCases.DamageToTheDead });
            list.Add(new Case { Name = "fake.removed-unit-reads-nothing", Run = FakeGameCases.RemovedUnitReadsNothing });
            list.Add(new Case { Name = "fake.revive-gives-full-life", Run = FakeGameCases.ReviveGivesFullLife });
            list.Add(new Case { Name = "fake.given-item-leaves-its-holder", Run = FakeGameCases.GivenItemLeavesItsHolder });
            list.Add(new Case { Name = "fake.item-given-away-in-its-drop", Run = FakeGameCases.ItemGivenAwayInItsDrop });
            list.Add(new Case { Name = "fake.time-never-goes-back", Run = FakeGameCases.TimeNeverGoesBack });
            list.Add(new Case { Name = "fake.removal-ends-between-wakes", Run = FakeGameCases.RemovalEndsBetweenWakes });
            list.Add(new Case { Name = "fake.removed-unit-calls-counted", Run = FakeGameCases.RemovedUnitCallsCounted });
            list.Add(new Case { Name = "fake.units-in-range-in-the-order-made", Run = FakeGameCases.UnitsInRangeInTheOrderMade });
            list.Add(new Case { Name = "fake.aura-of-a-removed-holder-stops", Run = FakeGameCases.AuraOfARemovedHolderStops });
            list.Add(new Case { Name = "fake.buff-kept-while-an-aura-reaches", Run = FakeGameCases.BuffKeptWhileAnAuraReaches });
            list.Add(new Case { Name = "fake.new-item-is-neutral-passives", Run = FakeGameCases.NewItemIsNeutralPassives });
            list.Add(new Case { Name = "fake.removed-item-reads-nothing", Run = FakeGameCases.RemovedItemReadsNothing });
            list.Add(new Case { Name = "fake.spawned-unit-faces-and-is-a-hero", Run = FakeGameCases.SpawnedUnitFacesAndIsAHero });
            list.Add(new Case { Name = "fake.mouse-buttons-past-three", Run = FakeGameCases.MouseButtonsPastThree });
            list.Add(new Case { Name = "fake.dummy-stop-inside-effect", Run = FakeGameCases.DummyStopInsideEffect });
            list.Add(new Case { Name = "fake.dummy-spell-taken-in-its-order", Run = FakeGameCases.DummySpellTakenInItsOrder });
            list.Add(new Case { Name = "fake.damage-world-armor", Run = FakeGameCases.DamageWorldArmor });
            list.Add(new Case { Name = "fake.damage-world-deaths", Run = FakeGameCases.DamageWorldDeaths });
            list.Add(new Case { Name = "fake.damage-world-armor-cuts-normal-only", Run = FakeGameCases.DamageWorldArmorCutsNormalOnly });
            list.Add(new Case { Name = "fake.damage-world-negative-armor", Run = FakeGameCases.DamageWorldNegativeArmor });
            list.Add(new Case { Name = "fake.removed-unit-reads-alive-in-its-frame", Run = FakeGameCases.RemovedUnitReadsAliveInItsFrame });
            list.Add(new Case { Name = "fake.removed-carried-item-drops-inside", Run = FakeGameCases.RemovedCarriedItemDropsInside });
            list.Add(new Case { Name = "fake.dummy-channel-moved-and-killed", Run = FakeGameCases.DummyChannelMovedAndKilled });
            list.Add(new Case { Name = "collections.set-keeps-order", Run = CollectionCases.SetKeepsOrder });
            list.Add(new Case { Name = "collections.set-remove-keeps-order", Run = CollectionCases.SetRemoveKeepsOrder });
            list.Add(new Case { Name = "collections.set-snapshot", Run = CollectionCases.SetSnapshot });
            list.Add(new Case { Name = "collections.map-keeps-order", Run = CollectionCases.MapKeepsOrder });
            list.Add(new Case { Name = "collections.map-remove", Run = CollectionCases.MapRemove });
            list.Add(new Case { Name = "errors.log-line", Run = ErrorCases.LogLine });
            list.Add(new Case { Name = "errors.screen-line", Run = ErrorCases.ScreenLine });
            list.Add(new Case { Name = "errors.log-line-where", Run = ErrorCases.LogLineWhere });
            list.Add(new Case { Name = "errors.screen-line-where", Run = ErrorCases.ScreenLineWhere });
            list.Add(new Case { Name = "errors.shows-at", Run = ErrorCases.ShowsAt });
            list.Add(new Case { Name = "errors.report-throttles", Run = ErrorCases.ReportThrottles });
            list.Add(new Case { Name = "errors.report-many-keys", Run = ErrorCases.ReportManyKeys });
            list.Add(new Case { Name = "names.of", Run = ErrorCases.NamesOf });
            list.Add(new Case { Name = "names.class-of-type", Run = ErrorCases.ClassOfType });
            list.Add(new Case { Name = "world.advance", Run = ErrorCases.WorldAdvance });
            list.Add(new Case { Name = "ownership.ends-newest-first", Run = OwnershipCases.EndsNewestFirst });
            list.Add(new Case { Name = "ownership.ends-grandchildren", Run = OwnershipCases.EndsGrandchildren });
            list.Add(new Case { Name = "ownership.end-once", Run = OwnershipCases.EndOnce });
            list.Add(new Case { Name = "ownership.end-inside-end", Run = OwnershipCases.EndInsideEnd });
        }

        /// <summary>Adds the first cases: the harness, collections, errors, ownership, timers, hooks, actors and objects (Lua allows 200 locals in a function, and each case made here is one).</summary>
        private static void AddFirst2(List<Case> list)
        {
            list.Add(new Case { Name = "ownership.adopt-into-ended", Run = OwnershipCases.AdoptIntoEnded });
            list.Add(new Case { Name = "ownership.child-ends-alone", Run = OwnershipCases.ChildEndsAlone });
            list.Add(new Case { Name = "ownership.adopt-while-ending", Run = OwnershipCases.AdoptWhileEnding });
            list.Add(new Case { Name = "ownership.error-does-not-stop", Run = OwnershipCases.ErrorDoesNotStop });
            list.Add(new Case { Name = "ownership.adopt-in-finish", Run = OwnershipCases.AdoptInFinish });
            list.Add(new Case { Name = "timers.after", Run = TimerCases.After });
            list.Add(new Case { Name = "timers.every", Run = TimerCases.Every });
            list.Add(new Case { Name = "timers.no-drift", Run = TimerCases.NoDrift });
            list.Add(new Case { Name = "timers.no-drift-woken-late", Run = TimerCases.NoDriftWokenLate });
            list.Add(new Case { Name = "timers.same-time-in-creation-order", Run = TimerCases.SameTimeInCreationOrder });
            list.Add(new Case { Name = "timers.many-in-due-order", Run = TimerCases.ManyInDueOrder });
            list.Add(new Case { Name = "timers.periodic-rearms-before-its-run", Run = TimerCases.PeriodicRearmsBeforeItsRun });
            list.Add(new Case { Name = "timers.same-instant-order", Run = TimerCases.SameInstantOrder });
            list.Add(new Case { Name = "timers.time-in-run-not-before-due", Run = TimerCases.TimeInRunNotBeforeDue });
            list.Add(new Case { Name = "timers.end-in-own-run", Run = TimerCases.EndInOwnRun });
            list.Add(new Case { Name = "timers.end-cancels", Run = TimerCases.EndCancels });
            list.Add(new Case { Name = "timers.owned", Run = TimerCases.OwnerAdopts });
            list.Add(new Case { Name = "timers.error-isolated", Run = TimerCases.ErrorIsolated });
            list.Add(new Case { Name = "timers.remaining", Run = TimerCases.Remaining });
            list.Add(new Case { Name = "hooks.overrides", Run = HookCases.Overrides });
            list.Add(new Case { Name = "hooks.cached", Run = HookCases.Cached });
            list.Add(new Case { Name = "hooks.second-word", Run = HookCases.SecondWord });
            list.Add(new Case { Name = "hooks.damage-listener", Run = HookCases.DamageListener });
            list.Add(new Case { Name = "hooks.seen-once-per-class", Run = HookCases.SeenOncePerClass });
            list.Add(new Case { Name = "hooks.reset-clears", Run = HookCases.ResetClears });
            list.Add(new Case { Name = "hooks.taken-in-and-ending", Run = HookCases.TakenInAndEnding });
            list.Add(new Case { Name = "hooks.reset", Run = HookCases.WidgetHooksReset });
            list.Add(new Case { Name = "hooks.ending-two", Run = HookCases.EndingTwo });
            list.Add(new Case { Name = "hooks.ending-throwing", Run = HookCases.EndingThrowing });
            list.Add(new Case { Name = "hooks.ending-none", Run = HookCases.EndingNone });
            list.Add(new Case { Name = "hooks.ending-reset", Run = HookCases.EndingReset });
            list.Add(new Case { Name = "events.need-listens-once", Run = HookCases.NeedListensOnce });
            list.Add(new Case { Name = "actors.add-and-get", Run = ActorCases.AddAndGet });
            list.Add(new Case { Name = "actors.remove", Run = ActorCases.RemoveOne });
            list.Add(new Case { Name = "actors.remove-all", Run = ActorCases.RemoveAllOf });
            list.Add(new Case { Name = "actors.remove-of-class", Run = ActorCases.RemoveOf });
            list.Add(new Case { Name = "actors.end-removes-last-first", Run = ActorCases.EndRemovesLastFirst });
            list.Add(new Case { Name = "actors.add-to-ended", Run = ActorCases.AddToEnded });
            list.Add(new Case { Name = "actors.add-to-ending", Run = ActorCases.AddToEnding });
            list.Add(new Case { Name = "actors.component-owns-timer", Run = ActorCases.ComponentOwnsTimer });
            list.Add(new Case { Name = "actors.error-in-onadded", Run = ActorCases.ErrorInOnAdded });
            list.Add(new Case { Name = "game.start-order", Run = ActorCases.GameStartOrder });
            list.Add(new Case { Name = "game.dispatch-removal", Run = ActorCases.GameDispatchRemoval });
            list.Add(new Case { Name = "game.start-added-during", Run = ActorCases.AddedDuringStart });
            list.Add(new Case { Name = "game.start-added-by-player", Run = ActorCases.AddedByPlayerAtStart });
            list.Add(new Case { Name = "players.get", Run = ActorCases.PlayersGet });
            list.Add(new Case { Name = "players.named", Run = ActorCases.PlayersNamed });
            list.Add(new Case { Name = "players.neutral", Run = ActorCases.PlayersNeutral });
            list.Add(new Case { Name = "players.start", Run = ActorCases.PlayersStart });
            list.Add(new Case { Name = "players.existing-out-of-range", Run = ActorCases.ExistingOutOfRange });
            list.Add(new Case { Name = "players.print", Run = PlayerCases.PlayersPrint });
            list.Add(new Case { Name = "players.print-seconds", Run = PlayerCases.PlayersPrintSeconds });
            list.Add(new Case { Name = "game.print", Run = PlayerCases.GamePrint });
        }

        /// <summary>Adds the cases from the full audit's timer findings; the one that needs Moonwell's clock exists only in a development build, and is named debug.* (see AddDebug).</summary>
        private static void AddAuditTimers(List<Case> list)
        {
            list.Add(new Case { Name = "timers.every-late-no-drift", Run = AuditTimerCases.EveryLateNoDrift });
            list.Add(new Case { Name = "timers.every-tiny-late", Run = AuditTimerCases.EveryTinyLate });
            list.Add(new Case { Name = "timers.every-milli-very-late", Run = AuditTimerCases.EveryMilliVeryLate });
            list.Add(new Case { Name = "timers.buff-ticks-late", Run = AuditTimerCases.BuffTicksLate });
            list.Add(new Case { Name = "timers.near-times-order", Run = AuditTimerCases.NearTimesOrder });
            list.Add(new Case { Name = "timers.near-times-many", Run = AuditTimerCases.NearTimesMany });
            list.Add(new Case { Name = "timers.after-zero-same-instant", Run = AuditTimerCases.AfterZeroSameInstant });
            list.Add(new Case { Name = "timers.after-zero-runaway", Run = AuditTimerCases.AfterZeroRunaway });
            list.Add(new Case { Name = "timers.runaway-many-timers", Run = AuditTimerCases.RunawayManyTimers });
            list.Add(new Case { Name = "timers.catch-up-not-runaway", Run = AuditTimerCases.CatchUpNotRunaway });
            list.Add(new Case { Name = "timers.every-zero-refused", Run = AuditTimerCases.EveryZeroRefused });
            list.Add(new Case { Name = "timers.remaining-in-every", Run = AuditTimerCases.RemainingInEvery });
#if DEBUG
            list.Add(new Case { Name = "debug.timers.no-drift-at-speed", Run = AuditTimerCases.NoDriftAtSpeed });
#endif
        }

        /// <summary>Adds the player, local, unit and inventory cases (Lua allows 200 locals in a function, and each case made here is one).</summary>
        private static void AddMiddle(List<Case> list)
        {
            list.Add(new Case { Name = "players.gold", Run = PlayerCases.PlayersGold });
            list.Add(new Case { Name = "players.states", Run = PlayerCases.PlayersStates });
            list.Add(new Case { Name = "players.gives-bounty", Run = PlayerCases.PlayersGivesBounty });
            list.Add(new Case { Name = "players.playing", Run = PlayerCases.PlayersPlaying });
            list.Add(new Case { Name = "players.slot-state", Run = PlayerCases.PlayersSlotState });
            list.Add(new Case { Name = "players.leave-order", Run = PlayerCases.PlayersLeaveOrder });
            list.Add(new Case { Name = "players.leave-listened-when-reacted", Run = PlayerCases.PlayersLeaveListenedWhenReacted });
            list.Add(new Case { Name = "players.name", Run = PlayerCases.PlayersName });
            list.Add(new Case { Name = "players.color", Run = PlayerCases.PlayersColor });
            list.Add(new Case { Name = "players.by-color", Run = PlayerCases.PlayersByColor });
            list.Add(new Case { Name = "players.by-color-in-game-only", Run = PlayerCases.PlayersByColorInGameOnly });
            list.Add(new Case { Name = "players.by-color-shared", Run = PlayerCases.PlayersByColorShared });
            list.Add(new Case { Name = "players.named-colors", Run = PlayerCases.PlayersNamedColors });
            list.Add(new Case { Name = "players.named-color-nobody", Run = PlayerCases.PlayersNamedColorNobody });
            list.Add(new Case { Name = "players.team", Run = PlayerCases.PlayersTeam });
            list.Add(new Case { Name = "players.race", Run = PlayerCases.PlayersRace });
            list.Add(new Case { Name = "damage.event-with-no-target", Run = DealCases.EventWithNoTarget });
            list.Add(new Case { Name = "players.sees-place", Run = PlayerCases.PlayersSeesPlace });
            list.Add(new Case { Name = "players.observer-and-difficulty", Run = PlayerCases.PlayersObserverAndDifficulty });
            list.Add(new Case { Name = "players.hint-and-warning-seconds", Run = MessageCases.HintAndWarningSeconds });
            list.Add(new Case { Name = "players.alliance", Run = PlayerCases.PlayersAlliance });
            list.Add(new Case { Name = "players.allied", Run = PlayerCases.PlayersAllied });
            list.Add(new Case { Name = "players.make-allies", Run = PlayerCases.PlayersMakeAllies });
            list.Add(new Case { Name = "players.make-allies-shared-vision", Run = PlayerCases.PlayersMakeAlliesSharedVision });
            list.Add(new Case { Name = "players.make-enemies", Run = PlayerCases.PlayersMakeEnemies });
            list.Add(new Case { Name = "players.neutral-alliances", Run = PlayerCases.PlayersNeutralAlliances });
            list.Add(new Case { Name = "players.alliance-with-self", Run = PlayerCases.PlayersAllianceWithSelf });
            list.Add(new Case { Name = "players.show-vision", Run = PlayerCases.PlayersShowVision });
            list.Add(new Case { Name = "players.share-control", Run = PlayerCases.PlayersShareControl });
            list.Add(new Case { Name = "players.show-chat", Run = PlayerCases.PlayersShowChat });
            list.Add(new Case { Name = "game.world-bounds", Run = PlayerCases.GameWorldBounds });
            list.Add(new Case { Name = "players.tech", Run = PlayerCases.PlayersTech });
            list.Add(new Case { Name = "players.no-limit", Run = PlayerCases.PlayersNoLimit });
            list.Add(new Case { Name = "players.max-allowed-by-id", Run = PlayerCases.PlayersMaxAllowedById });
            list.Add(new Case { Name = "players.ability-available", Run = PlayerCases.PlayersAbilityAvailable });
            list.Add(new Case { Name = "local.runs-for-local-player", Run = LocalCases.RunsForLocalPlayer });
            list.Add(new Case { Name = "local.skips-other-players", Run = LocalCases.SkipsOtherPlayers });
            list.Add(new Case { Name = "local.reads-keep-no-last-value", Run = LocalCases.ReadsKeepNoLastValue });
            list.Add(new Case { Name = "local.throw-leaves-reads-kept", Run = LocalCases.ThrowLeavesReadsKept });
            list.Add(new Case { Name = "local.marked-field-holds-its-value", Run = LocalCases.MarkedFieldHoldsItsValue });
            list.Add(new Case { Name = "local.guard.timer-start", Run = LocalCases.TimerStartIsReported });
            list.Add(new Case { Name = "local.guard.event-listen", Run = LocalCases.EventListenIsReported });
            list.Add(new Case { Name = "local.guard.first-use-listens", Run = LocalCases.FirstUseThatListensIsReported });
            list.Add(new Case { Name = "local.guard.nested-block", Run = LocalCases.NestedBlockIsOneBlock });
            list.Add(new Case { Name = "local.guard.local-things-silent", Run = LocalCases.LocalThingsAreSilent });
            list.Add(new Case { Name = "map.components-in-order", Run = MapCases.ComponentsInOrder });
            list.Add(new Case { Name = "map.components-not-added-early", Run = MapCases.ComponentsNotAddedEarly });
            list.Add(new Case { Name = "map.components-add-many", Run = MapCases.ComponentsAddMany });
            list.Add(new Case { Name = "map.begin-takes-in-placed", Run = MapCases.BeginTakesInPlaced });
        }

        /// <summary>Adds the player, local, unit and inventory cases (Lua allows 200 locals in a function, and each case made here is one).</summary>
        private static void AddMiddle2(List<Case> list)
        {
            list.Add(new Case { Name = "map.player-components-per-player", Run = MapCases.PlayerComponentsPerPlayer });
            list.Add(new Case { Name = "map.player-components-in-order", Run = MapCases.PlayerComponentsInOrder });
            list.Add(new Case { Name = "map.player-components-not-made-early", Run = MapCases.PlayerComponentsNotMadeEarly });
            list.Add(new Case { Name = "map.player-components-hear-placed-units", Run = MapCases.PlayerComponentsHearPlacedUnits });
            list.Add(new Case { Name = "map.player-component-maker-fails", Run = MapCases.PlayerComponentMakerFails });
            list.Add(new Case { Name = "map.player-components-none-listed", Run = MapCases.PlayerComponentsNoneListed });
            list.Add(new Case { Name = "units.subclass-add-many-keeps-parent", Run = MapCases.SubclassAddManyKeepsParent });
            list.Add(new Case { Name = "units.create-default-facing", Run = MapCases.CreateDefaultFacing });
            list.Add(new Case { Name = "map.settings-default-empty", Run = MapCases.SettingsDefaultEmpty });
            list.Add(new Case { Name = "map.balance-default", Run = MapCases.BalanceDefault });
            list.Add(new Case { Name = "types.fourcc", Run = UnitCases.FourCC });
            list.Add(new Case { Name = "types.duplicate", Run = UnitCases.Duplicate });
            list.Add(new Case { Name = "types.idof", Run = UnitCases.IdOf });
            list.Add(new Case { Name = "objects.upgrade-level", Run = ObjectKindCases.UpgradeLevel });
            list.Add(new Case { Name = "objects.id-twice", Run = ObjectKindCases.IdTwice });
            list.Add(new Case { Name = "objects.register-before-components", Run = ObjectKindCases.RegisterBeforeComponents });
            list.Add(new Case { Name = "units.registered-class", Run = UnitCases.RegisteredClass });
            list.Add(new Case { Name = "units.fallback-class", Run = UnitCases.FallbackClass });
            list.Add(new Case { Name = "units.components-before-enter", Run = UnitCases.ComponentsBeforeEnter });
            list.Add(new Case { Name = "units.sweep-detects-removal", Run = UnitCases.SweepDetectsRemoval });
            list.Add(new Case { Name = "units.remove", Run = UnitCases.Remove });
            list.Add(new Case { Name = "units.owned", Run = UnitCases.OwnedByOwner });
            list.Add(new Case { Name = "units.not-owned-by-current", Run = UnitCases.NotOwnedByCurrent });
            list.Add(new Case { Name = "units.create-generic", Run = UnitCases.CreateGeneric });
            list.Add(new Case { Name = "units.create-place", Run = UnitCases.CreatePlace });
            list.Add(new Case { Name = "units.sweep-continues-after-error", Run = UnitCases.SweepContinuesAfterError });
            list.Add(new Case { Name = "units.add-in-onleave", Run = UnitCases.AddInOnLeave });
            list.Add(new Case { Name = "units.enter", Run = UnitCases.Enter });
            list.Add(new Case { Name = "units.player-after-removal", Run = UnitCases.PlayerAfterRemoval });
            list.Add(new Case { Name = "units.player-set", Run = UnitCases.PlayerSet });
            list.Add(new Case { Name = "units.dictionary-key", Run = UnitCases.DictionaryKey });
            list.Add(new Case { Name = "units.life-and-mana", Run = UnitCases.LifeAndMana });
            list.Add(new Case { Name = "units.position", Run = UnitCases.Position });
            list.Add(new Case { Name = "units.teleport", Run = UnitCases.Teleport });
            list.Add(new Case { Name = "units.facing", Run = UnitCases.Facing });
            list.Add(new Case { Name = "units.level", Run = UnitCases.Level });
            list.Add(new Case { Name = "units.kill", Run = UnitCases.Kill });
            list.Add(new Case { Name = "units.kill-gone", Run = UnitCases.KillGone });
            list.Add(new Case { Name = "units.explodes", Run = UnitCases.Explodes });
            list.Add(new Case { Name = "units.explodes-gone", Run = UnitCases.ExplodesGone });
            list.Add(new Case { Name = "units.kill-twice", Run = UnitCases.KillTwice });
        }

        /// <summary>Adds the player, local, unit and inventory cases (Lua allows 200 locals in a function, and each case made here is one).</summary>
        private static void AddMiddle3(List<Case> list)
        {
            list.Add(new Case { Name = "units.kill-leaves-no-life", Run = UnitCases.KillLeavesNoLife });
            list.Add(new Case { Name = "units.life-below-threshold", Run = UnitCases.LifeBelowThreshold });
            list.Add(new Case { Name = "units.pause", Run = UnitCases.Pause });
            list.Add(new Case { Name = "units.scale", Run = UnitCases.Scale });
            list.Add(new Case { Name = "units.scale-unset-outside-and-inside", Run = ScaleCases.UnsetReadOutsideAndInside });
            list.Add(new Case { Name = "units.scale-by-a-factor", Run = ScaleCases.ScaledByAFactor });
            list.Add(new Case { Name = "units.scale-set-then-read", Run = ScaleCases.SetThenRead });
            list.Add(new Case { Name = "units.scale-declared-and-inherited", Run = ScaleCases.DeclaredAndInherited });
            list.Add(new Case { Name = "units.scale-hero", Run = ScaleCases.HeroScale });
            list.Add(new Case { Name = "units.tint", Run = UnitCases.Tint });
            list.Add(new Case { Name = "units.team-color", Run = UnitCases.TeamColor });
            list.Add(new Case { Name = "units.fly-height", Run = UnitCases.FlyHeight });
            list.Add(new Case { Name = "units.gone-reads-last", Run = UnitCases.GoneReadsLast });
            list.Add(new Case { Name = "units.game-buff-filters", Run = UnitCases.GameBuffFilters });
            list.Add(new Case { Name = "units.fly-height-ground", Run = UnitCases.FlyHeightGroundUnit });
            list.Add(new Case { Name = "units.max-clamps", Run = UnitCases.MaxClampsLifeAndMana });
            list.Add(new Case { Name = "units.max-last-values", Run = UnitCases.MaxLastValues });
            list.Add(new Case { Name = "units.fly-height-has-amrf", Run = UnitCases.FlyHeightWithAmrf });
            list.Add(new Case { Name = "units.paused-gone-before-sweep", Run = UnitCases.PausedGoneBeforeSweep });
            list.Add(new Case { Name = "units.gone-before-sweep", Run = UnitCases.GoneBeforeSweep });
            list.Add(new Case { Name = "units.gone-before-sweep-local", Run = UnitCases.GoneBeforeSweepInLocal });
            list.Add(new Case { Name = "units.unkept-read-reported", Run = UnitCases.UnkeptReadReported });
            list.Add(new Case { Name = "units.death-keeps-place", Run = UnitCases.DeathKeepsPlace });
            list.Add(new Case { Name = "units.type-id-follows-morph", Run = UnitCases.TypeIdFollowsMorph });
            list.Add(new Case { Name = "units.order-immediate", Run = UnitCases.OrderImmediate });
            list.Add(new Case { Name = "units.order-point", Run = UnitCases.OrderPoint });
            list.Add(new Case { Name = "units.order-target", Run = UnitCases.OrderTarget });
            list.Add(new Case { Name = "units.order-gone", Run = UnitCases.OrderGone });
            list.Add(new Case { Name = "units.use-item", Run = UnitCases.UseItem });
            list.Add(new Case { Name = "units.add-ability-an-item-gives", Run = UnitCases.AddAbilityAnItemGives });
            list.Add(new Case { Name = "units.name", Run = UnitCases.NameReadAndSet });
            list.Add(new Case { Name = "units.given-name", Run = UnitCases.GivenNameRead });
            list.Add(new Case { Name = "units.icon", Run = UnitCases.IconRead });
            list.Add(new Case { Name = "units.objectNameAndIconById", Run = UnitCases.ObjectNameAndIconById });
            list.Add(new Case { Name = "units.level-set-with-handle", Run = UnitCases.LevelSetWithHandleDoesNothing });
            list.Add(new Case { Name = "units.shared-without-handle", Run = UnitCases.SharedWithoutHandle });
            list.Add(new Case { Name = "defaults.reads-type-values", Run = UnitCases.DefaultReadsTypeValues });
            list.Add(new Case { Name = "defaults.once-per-type", Run = UnitCases.DefaultOncePerType });
            list.Add(new Case { Name = "defaults.runs-default-first", Run = DefaultRunCases.DefaultFirst });
            list.Add(new Case { Name = "defaults.runs-unit-first", Run = DefaultRunCases.UnitFirst });
            list.Add(new Case { Name = "defaults.runs-under-a-base", Run = DefaultRunCases.DefaultsUnderABase });
            list.Add(new Case { Name = "defaults.runs-kind-base", Run = DefaultRunCases.DefaultsOfAKindBase });
            list.Add(new Case { Name = "defaults.runs-read-before-registration", Run = DefaultRunCases.DefaultReadBeforeItsRegistration });
            list.Add(new Case { Name = "defaults.runs-class-never-registered", Run = DefaultRunCases.DefaultOfAClassNeverRegistered });
            list.Add(new Case { Name = "defaults.runs-item", Run = DefaultRunCases.ItemDefaults });
            list.Add(new Case { Name = "defaults.runs-hero", Run = DefaultRunCases.HeroDefaults });
            list.Add(new Case { Name = "defaults.of-one-class-are-equal", Run = UnitCases.DefaultsOfOneClassAreEqual });
            list.Add(new Case { Name = "defaults.removed-unit", Run = UnitCases.DefaultOfRemovedUnit });
            list.Add(new Case { Name = "defaults.make-no-unit", Run = UnitCases.DefaultMakesNoUnit });
            list.Add(new Case { Name = "defaults.read-in-its-constructor", Run = UnitCases.DefaultReadInItsConstructor });
            list.Add(new Case { Name = "defaults.class-registered-later", Run = UnitCases.DefaultOfClassRegisteredLater });
            list.Add(new Case { Name = "defaults.class-without-its-maker-yet", Run = UnitCases.DefaultOfClassWithoutItsMakerYet });
            list.Add(new Case { Name = "defaults.unregistered-from-object", Run = UnitCases.DefaultOfUnregisteredFromObject });
            list.Add(new Case { Name = "defaults.unknown-type-name-empty", Run = UnitCases.DefaultNameOfUnknownTypeIsEmpty });
            list.Add(new Case { Name = "units.replace-fails-keeps-unit", Run = UnitCases.ReplaceThatFailsKeepsTheUnit });
            list.Add(new Case { Name = "units.inventory", Run = ItemCases.Inventory });
            list.Add(new Case { Name = "units.inventory-limits", Run = ItemCases.InventoryLimits });
            list.Add(new Case { Name = "units.inventory-gone", Run = ItemCases.InventoryGone });
        }

        /// <summary>Adds the cases for the frames world a Simulation installs.</summary>
        private static void AddSimulationFrames(List<Case> list)
        {
            list.Add(new Case { Name = "frames.simulation-start-screen", Run = SimulationFramesCases.StartScreen });
            list.Add(new Case { Name = "frames.simulation-click-refused", Run = SimulationFramesCases.ClickRefused });
            list.Add(new Case { Name = "frames.simulation-before-start", Run = SimulationFramesCases.BeforeStart });
            list.Add(new Case { Name = "frames.simulation-click-panel-with-clicked", Run = SimulationFramesCases.ClickPanelWithClicked });
            list.Add(new Case { Name = "frames.simulation-progress-bar-value", Run = SimulationFramesCases.ProgressBarValue });
            list.Add(new Case { Name = "frames.simulation-rect-of-anchors", Run = SimulationFramesCases.RectOfAnchors });
            list.Add(new Case { Name = "frames.simulation-rect-of-parents-fills-ties", Run = SimulationFramesCases.RectOfParentsFillsAndTies });
            list.Add(new Case { Name = "frames.simulation-rect-of-refused", Run = SimulationFramesCases.RectOfRefused });
            list.Add(new Case { Name = "frames.simulation-rect-of-hud", Run = SimulationFramesCases.RectOfHud });
        }

        /// <summary>Adds the cases of the input world a simulation installs.</summary>
        private static void AddSimulationInput(List<Case> list)
        {
            list.Add(new Case { Name = "input.simulation.press-runs-the-reactions", Run = SimulationInputCases.PressRunsTheReactions });
            list.Add(new Case { Name = "input.simulation.press-with-modifiers", Run = SimulationInputCases.PressWithModifiers });
            list.Add(new Case { Name = "input.simulation.held-key-repeats", Run = SimulationInputCases.HeldKeyRepeats });
            list.Add(new Case { Name = "input.simulation.lost-keyboard", Run = SimulationInputCases.LostKeyboard });
            list.Add(new Case { Name = "input.simulation.chat-box-takes-the-keys", Run = SimulationInputCases.ChatBoxTakesTheKeys });
            list.Add(new Case { Name = "input.simulation.keys-refused", Run = SimulationInputCases.KeysRefused });
            list.Add(new Case { Name = "input.simulation.click-on-the-ground", Run = SimulationInputCases.ClickOnTheGround });
            list.Add(new Case { Name = "input.simulation.held-button-and-moves", Run = SimulationInputCases.HeldButtonAndMoves });
            list.Add(new Case { Name = "input.simulation.cursor-reads", Run = SimulationInputCases.CursorReads });
            list.Add(new Case { Name = "input.simulation.camera-set-pan-and-glide", Run = SimulationInputCases.CameraSetPanAndGlide });
            list.Add(new Case { Name = "input.simulation.cameras-per-player", Run = SimulationInputCases.CamerasPerPlayer });
            list.Add(new Case { Name = "input.simulation.camera-follows-a-unit", Run = SimulationInputCases.CameraFollowsAUnit });
            list.Add(new Case { Name = "input.simulation.camera-bounds", Run = SimulationInputCases.CameraBounds });
            list.Add(new Case { Name = "input.simulation.camera-applies-a-setup", Run = SimulationInputCases.CameraAppliesASetup });
            list.Add(new Case { Name = "input.simulation.camera-starts-at-the-start-location", Run = SimulationInputCases.CameraStartsAtTheStartLocation });
            list.Add(new Case { Name = "input.simulation.camera-fields-are-new-at-once", Run = SimulationInputCases.CameraFieldsAreNewAtOnce });
            list.Add(new Case { Name = "input.simulation.camera-pan-goes-towards-the-unclamped-place", Run = SimulationInputCases.CameraPanGoesTowardsTheUnclampedPlace });
            list.Add(new Case { Name = "input.simulation.camera-reset-ends-a-follow-and-a-setup-names-every-field", Run = SimulationInputCases.CameraResetEndsAFollowAndASetupNamesEveryField });
            list.Add(new Case { Name = "input.simulation.camera-locks-shake-and-reset", Run = SimulationInputCases.CameraLocksShakeAndReset });
            list.Add(new Case { Name = "input.simulation.follow-camera-takes-the-input", Run = SimulationInputCases.FollowCameraTakesTheInput });
            list.Add(new Case { Name = "input.simulation.cinematic-moves-the-watchers", Run = SimulationInputCases.CinematicMovesTheWatchers });
            list.Add(new Case { Name = "input.simulation.install-again", Run = SimulationInputCases.InstallAgain });
            list.Add(new Case { Name = "input.simulation.no-input-world", Run = SimulationInputCases.NoInputWorld });
        }

        /// <summary>Adds the frames package's cases.</summary>
        private static void AddFrames(List<Case> list)
        {
            list.Add(new Case { Name = "frames.install", Run = FrameCases.Install });
            list.Add(new Case { Name = "frames.add-makes", Run = FrameCases.AddMakes });
            list.Add(new Case { Name = "frames.child-in-parent", Run = FrameCases.ChildInParent });
            list.Add(new Case { Name = "frames.tree-before-add", Run = FrameCases.TreeBeforeAdd });
            list.Add(new Case { Name = "frames.ended-parent", Run = FrameCases.EndedParent });
            list.Add(new Case { Name = "frames.shown-to", Run = FrameCases.ShownTo });
            list.Add(new Case { Name = "frames.child-shown-to", Run = FrameCases.ChildShownTo });
            list.Add(new Case { Name = "frames.anchor-default", Run = FrameCases.AnchorDefault });
            list.Add(new Case { Name = "frames.anchor-offset", Run = FrameCases.AnchorOffset });
            list.Add(new Case { Name = "frames.attach", Run = FrameCases.Attach });
            list.Add(new Case { Name = "frames.attach-later-sibling", Run = FrameCases.AttachLaterSibling });
            list.Add(new Case { Name = "frames.fill", Run = FrameCases.Fill });
            list.Add(new Case { Name = "frames.size-scale", Run = FrameCases.SizeScale });
            list.Add(new Case { Name = "frames.visible-enabled-alpha-level", Run = FrameCases.VisibleEnabledAlphaLevel });
            list.Add(new Case { Name = "frames.set-before-add", Run = FrameCases.SetBeforeAdd });
            list.Add(new Case { Name = "frames.after-end", Run = FrameCases.AfterEnd });
            list.Add(new Case { Name = "frames.label", Run = FrameCases.Label });
            list.Add(new Case { Name = "frames.label-lets-clicks-through", Run = FrameCases.LabelLetsClicksThrough });
            list.Add(new Case { Name = "frames.text.measure", Run = TextFitCases.Measure });
            list.Add(new Case { Name = "frames.text.measure-wraps", Run = TextFitCases.MeasureWraps });
            list.Add(new Case { Name = "frames.text.trailing-space", Run = TextFitCases.TrailingSpace });
            list.Add(new Case { Name = "frames.text.wrap-at-spaces", Run = TextFitCases.WrapAtSpaces });
            list.Add(new Case { Name = "frames.text.game-widths", Run = TextFitCases.GameWidths });
            list.Add(new Case { Name = "frames.text.game-letters", Run = TextFitCases.GameLetters });
            list.Add(new Case { Name = "frames.text.game-kerning", Run = TextFitCases.GameKerning });
            list.Add(new Case { Name = "frames.text.game-sizes", Run = TextFitCases.GameSizes });
            list.Add(new Case { Name = "frames.text.game-pixel-advances", Run = TextFitCases.GamePixelAdvances });
            list.Add(new Case { Name = "frames.text.game-long-run", Run = TextFitCases.GameLongRun });
            list.Add(new Case { Name = "frames.text.game-pixel-sizes", Run = TextHeightCases.GamePixelSizes });
            list.Add(new Case { Name = "frames.text.game-widths-on-windows", Run = TextHeightCases.GameWidthsOnWindows });
            list.Add(new Case { Name = "frames.text.game-letters-alone", Run = TextHeightCases.GameLettersAlone });
            list.Add(new Case { Name = "frames.text.game-advances-on-windows", Run = TextHeightCases.GameAdvancesOnWindows });
            list.Add(new Case { Name = "frames.text.game-texts-on-windows", Run = TextHeightCases.GameTextsOnWindows });
            list.Add(new Case { Name = "frames.text.game-pixel-sizes-every-window", Run = TextHeightCases.GamePixelSizesAtEveryWindow });
            list.Add(new Case { Name = "frames.text.game-kerning-every-size", Run = TextHeightCases.GameKerningAtEverySize });
            list.Add(new Case { Name = "frames.text.game-kerning-new-sizes", Run = TextHeightCases.GameKerningAtNewSizes });
            list.Add(new Case { Name = "frames.text.kerning-across-colour-code", Run = TextFitCases.KerningAcrossColourCode });
            list.Add(new Case { Name = "frames.text.latin1-widths", Run = TextBeyondAsciiCases.Latin1Widths });
            list.Add(new Case { Name = "frames.text.no-glyph-no-width", Run = TextBeyondAsciiCases.NoGlyphNoWidth });
        list.Add(new Case { Name = "frames.text.font-file-glyphs", Run = TextBeyondAsciiCases.FontFileGlyphs });
            list.Add(new Case { Name = "frames.text.latin1-kerning", Run = TextBeyondAsciiCases.Latin1Kerning });
        list.Add(new Case { Name = "frames.text.smorgasbord", Run = TextBeyondAsciiCases.Smorgasbord });
        list.Add(new Case { Name = "frames.text.tab-has-no-width", Run = TextBeyondAsciiCases.TabHasNoWidth });
        list.Add(new Case { Name = "frames.text.no-glyph-keeps-kerning", Run = TextBeyondAsciiCases.NoGlyphKeepsKerning });
            list.Add(new Case { Name = "frames.text.beyond-ascii-wraps", Run = TextBeyondAsciiCases.BeyondAsciiWraps });
            list.Add(new Case { Name = "frames.text.beyond-ascii-register", Run = TextBeyondAsciiCases.BeyondAsciiRegister });
            list.Add(new Case { Name = "frames.text.screen-height", Run = TextFitCases.ScreenHeightSetting });
            list.Add(new Case { Name = "frames.text.windows", Run = TextFitCases.WidthsOnOtherWindows });
            list.Add(new Case { Name = "frames.text.widest", Run = TextFitCases.WidestMeasure });
            list.Add(new Case { Name = "frames.text.widest-cost", Run = TextFitCases.WidestMeasureCost });
            list.Add(new Case { Name = "frames.text.game-wrap-counts", Run = TextFitCases.GameWrapCounts });
            list.Add(new Case { Name = "frames.text.wrap-leading-spaces", Run = TextFitCases.WrapLeadingSpaces });
            list.Add(new Case { Name = "frames.text.tooltip-fit-text", Run = TextFitCases.TooltipFitText });
            list.Add(new Case { Name = "frames.text.rich-tooltip-fit-text", Run = TextFitCases.RichTooltipFitText });
            list.Add(new Case { Name = "frames.text.overflow-clip", Run = TextFitCases.OverflowClip });
            list.Add(new Case { Name = "frames.text.overflow-keeps-colour", Run = TextFitCases.OverflowKeepsColour });
            list.Add(new Case { Name = "frames.text.overflow-scroll", Run = TextFitCases.OverflowScroll });
            list.Add(new Case { Name = "frames.show-local", Run = FrameCases.ShowLocal });
            list.Add(new Case { Name = "frames.visible-local", Run = FrameCases.VisibleLocal });
            list.Add(new Case { Name = "frames.show-name-of", Run = FrameCases.ShowNameOf });
            list.Add(new Case { Name = "frames.label-scale-keeps-place", Run = FrameCases.LabelScaleKeepsPlace });
            list.Add(new Case { Name = "frames.scale-keeps-place", Run = FrameCases.ScaleKeepsPlace });
            list.Add(new Case { Name = "frames.add-placed", Run = FrameCases.AddPlaced });
            list.Add(new Case { Name = "frames.label-text-template", Run = FrameCases.LabelTextTemplate });
            list.Add(new Case { Name = "frames.label-text-template-pool", Run = FrameCases.LabelTextTemplatePool });
            list.Add(new Case { Name = "frames.image", Run = FrameCases.Image });
            list.Add(new Case { Name = "frames.panel-look", Run = FrameCases.PanelLook });
            list.Add(new Case { Name = "frames.panel-empty", Run = FrameCases.PanelEmpty });
            list.Add(new Case { Name = "frames.panel-inset", Run = FrameCases.PanelInset });
            list.Add(new Case { Name = "frames.install-loads-toc", Run = FrameCases.InstallLoadsToc });
            list.Add(new Case { Name = "frames.row", Run = FrameCases.Row });
            list.Add(new Case { Name = "frames.column", Run = FrameCases.Column });
            list.Add(new Case { Name = "frames.grid", Run = FrameCases.Grid });
            list.Add(new Case { Name = "frames.row-closes-up", Run = FrameCases.RowClosesUp });
            list.Add(new Case { Name = "frames.wheel-notches", Run = FrameCases.WheelNotches });
            list.Add(new Case { Name = "frames.event-for-ended-frame", Run = FrameCases.EventForEndedFrame });
            list.Add(new Case { Name = "frames.event-for-reused-frame", Run = FrameCases.EventForReusedFrame });
            list.Add(new Case { Name = "frames.event-from-another-player", Run = FrameCases.EventFromAnotherPlayer });
            list.Add(new Case { Name = "frames.handler-throws", Run = FrameCases.HandlerThrows });
            list.Add(new Case { Name = "frames.listening-label-takes-mouse", Run = FrameCases.ListeningLabelTakesMouse });
            list.Add(new Case { Name = "frames.listening-image-gets-catcher", Run = FrameCases.ListeningImageGetsCatcher });
            list.Add(new Case { Name = "frames.button", Run = FrameCases.Button });
            list.Add(new Case { Name = "frames.double-click", Run = FrameCases.DoubleClick });
            list.Add(new Case { Name = "frames.click-gives-keyboard-back", Run = FrameCases.ClickGivesKeyboardBack });
            list.Add(new Case { Name = "frames.icon-button", Run = FrameCases.IconButton });
            list.Add(new Case { Name = "frames.check-box", Run = FrameCases.CheckBox });
            list.Add(new Case { Name = "frames.slider", Run = FrameCases.Slider });
            list.Add(new Case { Name = "frames.text-box", Run = FrameCases.TextBox });
            list.Add(new Case { Name = "frames.value-control-for-everyone-reported", Run = FrameCases.ValueControlForEveryoneReported });
            list.Add(new Case { Name = "frames.set-value-runs-nothing", Run = FrameCases.SetValueRunsNothing });
            list.Add(new Case { Name = "frames.slider-fast", Run = FrameCases.SliderFast });
        }

        /// <summary>Adds the frames package's cases.</summary>
        private static void AddFrames2(List<Case> list)
        {
            list.Add(new Case { Name = "frames.text-box-keeps-keyboard", Run = FrameCases.TextBoxKeepsKeyboard });
            list.Add(new Case { Name = "frames.text-area", Run = FrameCases.TextArea });
            list.Add(new Case { Name = "frames.progress-bar", Run = FrameCases.ProgressBar });
            list.Add(new Case { Name = "frames.label-colour", Run = FrameCases.LabelColour });
            list.Add(new Case { Name = "frames.label-effect", Run = FrameCases.LabelEffect });
            list.Add(new Case { Name = "frames.text-effects-share-timer", Run = FrameCases.TextEffectsShareTimer });
            list.Add(new Case { Name = "frames.tooltip", Run = FrameCases.Tooltip });
            list.Add(new Case { Name = "frames.tooltip-on-screen", Run = FrameCases.TooltipOnScreen });
            list.Add(new Case { Name = "frames.tooltip-on-image", Run = FrameCases.TooltipOnImage });
            list.Add(new Case { Name = "frames.tooltip-for-one-player", Run = FrameCases.TooltipForOnePlayer });
            list.Add(new Case { Name = "frames.tooltip-ends-with-its-frame", Run = FrameCases.TooltipEndsWithItsFrame });
            list.Add(new Case { Name = "frames.tooltip-cleared", Run = FrameCases.TooltipCleared });
            list.Add(new Case { Name = "frames.tooltip-over-layer", Run = FrameCases.TooltipOverLayer });
            list.Add(new Case { Name = "frames.tooltip-ended-by-map", Run = FrameCases.TooltipEndedByMap });
            list.Add(new Case { Name = "frames.tooltip-never-given-twice", Run = FrameCases.TooltipNeverGivenTwice });
            list.Add(new Case { Name = "frames.tooltip-left-by-ended-frame", Run = FrameCases.TooltipLeftByEndedFrame });
            list.Add(new Case { Name = "frames.taken-away-tooltips-share-nothing", Run = FrameCases.TakenAwayTooltipsShareNothing });
            list.Add(new Case { Name = "frames.pool-keeps-parents", Run = FrameCases.PoolKeepsParents });
            list.Add(new Case { Name = "frames.tooltip-given-twice-refused", Run = FrameCases.TooltipGivenTwiceRefused });
            list.Add(new Case { Name = "frames.frame-added-twice-refused", Run = FrameCases.FrameAddedTwiceRefused });
            list.Add(new Case { Name = "frames.kept-keyboard-gives-nothing-back", Run = FrameCases.KeptKeyboardGivesNothingBack });
            list.Add(new Case { Name = "frames.late-listening-keeps-catcher-beneath", Run = FrameCases.LateListeningKeepsCatcherBeneath });
            list.Add(new Case { Name = "frames.slider-range-keeps-value", Run = FrameCases.SliderRangeKeepsValue });
            list.Add(new Case { Name = "frames.click-on-disabled-gives-nothing-back", Run = FrameCases.ClickOnDisabledGivesNothingBack });
            list.Add(new Case { Name = "frames.end-hides", Run = FrameCases.EndHides });
            list.Add(new Case { Name = "frames.pool-reuse", Run = FrameCases.PoolReuse });
            list.Add(new Case { Name = "frames.pool-fits", Run = FrameCases.PoolFits });
            list.Add(new Case { Name = "frames.made-keeps-no-children", Run = FrameCases.MadeKeepsNoChildren });
            list.Add(new Case { Name = "frames.unknown-template", Run = FrameCases.UnknownTemplate });
            list.Add(new Case { Name = "frames.screen-edges", Run = FrameCases.ScreenEdges });
            list.Add(new Case { Name = "frames.grid-set-after-add", Run = FrameCases.GridSetAfterAdd });
            list.Add(new Case { Name = "frames.progress-bar-filled-over", Run = FrameCases.ProgressBarFilledOver });
            list.Add(new Case { Name = "frames.slider-echo-after-drag", Run = FrameCases.SliderEchoAfterDrag });
            list.Add(new Case { Name = "frames.text-box-echo-after-typing", Run = FrameCases.TextBoxEchoAfterTyping });
            list.Add(new Case { Name = "frames.attach-to-unmade", Run = FrameCases.AttachToUnmade });
            list.Add(new Case { Name = "frames.fill-unmade", Run = FrameCases.FillUnmade });
            list.Add(new Case { Name = "frames.tied-to-ended", Run = FrameCases.TiedToEnded });
            list.Add(new Case { Name = "frames.tied-still-pooled", Run = FrameCases.TiedStillPooled });
            list.Add(new Case { Name = "frames.added-again-refused", Run = FrameCases.AddedAgainRefused });
            list.Add(new Case { Name = "frames.tooltip-gone-lets-clicks-through", Run = FrameCases.TooltipGoneLetsClicksThrough });
            list.Add(new Case { Name = "frames.turned-off-then-listened", Run = FrameCases.TurnedOffThenListened });
            list.Add(new Case { Name = "frames.one-side-keeps-template", Run = FrameCases.OneSideKeepsTemplate });
            list.Add(new Case { Name = "frames.progress-bar-follows-resize", Run = FrameCases.ProgressBarFollowsResize });
            list.Add(new Case { Name = "frames.model-view", Run = FrameCases.ModelView });
            list.Add(new Case { Name = "frames.progress-bar-cuts-a-bar-look", Run = FrameCases.ProgressBarCutsABarLook });
            list.Add(new Case { Name = "frames.fill-loop-refused", Run = FrameCases.FillLoopRefused });
            list.Add(new Case { Name = "frames.tied-inside-ended", Run = FrameCases.TiedInsideEnded });
            list.Add(new Case { Name = "frames.tie-to-ended-refused", Run = FrameCases.TieToEndedRefused });
            list.Add(new Case { Name = "frames.unmade-tied-holds", Run = FrameCases.UnmadeTiedHolds });
        }

        /// <summary>Adds the frames package's cases.</summary>
        private static void AddFrames3(List<Case> list)
        {
            list.Add(new Case { Name = "frames.slider-same-value-after-drag", Run = FrameCases.SliderSameValueAfterDrag });
            list.Add(new Case { Name = "frames.text-box-same-text-after-typing", Run = FrameCases.TextBoxSameTextAfterTyping });
            list.Add(new Case { Name = "frames.slider-pool-keeps-range", Run = FrameCases.SliderPoolKeepsRange });
            list.Add(new Case { Name = "frames.text-box-limit-kept", Run = FrameCases.TextBoxLimitKept });
            list.Add(new Case { Name = "frames.enabled-for-reads", Run = EnabledForCases.ReadsPerPlayer });
            list.Add(new Case { Name = "frames.enabled-for-their-machine", Run = EnabledForCases.TurnsOffOnTheirMachine });
            list.Add(new Case { Name = "frames.enabled-for-independent", Run = EnabledForCases.IndependentOfEnabled });
            list.Add(new Case { Name = "frames.enabled-for-guard-click", Run = EnabledForCases.GuardDropsClick });
            list.Add(new Case { Name = "frames.enabled-for-guard-every-machine", Run = EnabledForCases.GuardDropsOnEveryMachine });
            list.Add(new Case { Name = "frames.enabled-for-guard-other-events", Run = EnabledForCases.GuardDropsOtherEvents });
            list.Add(new Case { Name = "frames.enabled-for-guard-slider-echo", Run = EnabledForCases.GuardRetiresSliderEcho });
            list.Add(new Case { Name = "frames.enabled-for-icon-button", Run = EnabledForCases.IconButtonGreyOnTheirMachineOnly });
            list.Add(new Case { Name = "frames.enabled-for-made-after", Run = EnabledForCases.MadeAfterIsOff });
            list.Add(new Case { Name = "frames.enabled-for-pool", Run = EnabledForCases.PoolDoesNotCarryOff });
            list.Add(new Case { Name = "frames.enabled-for-catchers", Run = EnabledForCases.CatchersFollow });
            list.Add(new Case { Name = "frames.enabled-for-ended", Run = EnabledForCases.EndedDoesNothing });
            list.Add(new Case { Name = "frames.enabled-for-simulation", Run = SimulationFramesCases.ClickOffForOnePlayer });
            list.Add(new Case { Name = "frames.load-enabled-for", Run = FramesLoadCases.OffForOnePlayer });
            list.Add(new Case { Name = "hud.looked-up-at-install", Run = HudCases.LookedUpAtInstall });
            list.Add(new Case { Name = "hud.piece-for-one-player", Run = HudCases.PieceForOnePlayer });
            list.Add(new Case { Name = "hud.command-button-by-scale", Run = HudCases.CommandButtonByScale });
            list.Add(new Case { Name = "hud.whole-hud", Run = HudCases.WholeHud });
            list.Add(new Case { Name = "hud.move-piece", Run = HudCases.MovePiece });
            list.Add(new Case { Name = "hud.portrait-fill", Run = HudCases.PortraitFill });
            list.Add(new Case { Name = "hud.portrait-picture", Run = HudCases.PortraitPicture });
            list.Add(new Case { Name = "hud.portrait-picture-hidden-hud", Run = HudCases.PortraitPictureHiddenHud });
            list.Add(new Case { Name = "hud.fill-piece", Run = HudCases.FillPiece });
            list.Add(new Case { Name = "menu.buttons-for-one-player", Run = MenuCases.ButtonsForOnePlayer });
            list.Add(new Case { Name = "menu.on-the-other-machine", Run = MenuCases.OnTheOtherMachine });
            list.Add(new Case { Name = "menu.text-given-back", Run = MenuCases.TextGivenBack });
            list.Add(new Case { Name = "menu.set-once-and-kept", Run = MenuCases.SetOnceAndKept });
            list.Add(new Case { Name = "menu.untouched-left-alone", Run = MenuCases.UntouchedLeftAlone });
            list.Add(new Case { Name = "menu.button-the-game-lacks", Run = MenuCases.ButtonTheGameLacks });
            list.Add(new Case { Name = "menu.after-load", Run = MenuCases.AfterLoad });
            list.Add(new Case { Name = "menu.after-load-frames-late", Run = MenuCases.AfterLoadWhenFramesAreLate });
            list.Add(new Case { Name = "hud.add-to-game-frame", Run = HudCases.AddToGameFrame });
            list.Add(new Case { Name = "hud.frame-over-minimap", Run = HudCases.FrameOverMinimap });
            list.Add(new Case { Name = "hud.frame-to-piece", Run = HudCases.FrameToPiece });
            list.Add(new Case { Name = "hud.moved-button-leaves-nothing", Run = HudCases.MovedButtonLeavesNothing });
            list.Add(new Case { Name = "hud.hidden-hud-hides-blocker", Run = HudCases.HiddenHudHidesBlocker });
            list.Add(new Case { Name = "hud.item-buttons-alone", Run = HudCases.ItemButtonsAlone });
            list.Add(new Case { Name = "hud.glows-with-hero-buttons", Run = HudCases.GlowsWithHeroButtons });
            list.Add(new Case { Name = "hud.selection-icons-alone", Run = HudCases.SelectionIconsAlone });
            list.Add(new Case { Name = "hud.build-queue-alone", Run = HudCases.BuildQueueAlone });
            list.Add(new Case { Name = "hud.after-cinematic", Run = HudCases.AfterCinematic });
#if DEBUG
            list.Add(new Case { Name = "debug.hud.frame-tree", Run = HudCases.FrameTreeCommand });
            list.Add(new Case { Name = "debug.hud.frame-tree-simple-parent", Run = HudCases.FrameTreeSimpleParent });
#endif
            list.Add(new Case { Name = "frames.load-makes-again", Run = FramesLoadCases.MakesAgain });
            list.Add(new Case { Name = "frames.load-events", Run = FramesLoadCases.Events });
            list.Add(new Case { Name = "frames.load-ended-stay-gone", Run = FramesLoadCases.EndedStayGone });
            list.Add(new Case { Name = "frames.load-template-parts", Run = FramesLoadCases.TemplateParts });
            list.Add(new Case { Name = "frames.load-hud", Run = FramesLoadCases.Hud });
            list.Add(new Case { Name = "frames.load-over-minimap", Run = FramesLoadCases.OverMinimap });
            list.Add(new Case { Name = "frames.load-reaction", Run = FramesLoadCases.Reaction });
            list.Add(new Case { Name = "frames.progress-bar-value-before-bounds", Run = OrderFreeCases.ProgressBarValueBeforeBounds });
            list.Add(new Case { Name = "frames.progress-bar-draws-within-bounds", Run = OrderFreeCases.ProgressBarDrawsWithinBounds });
            list.Add(new Case { Name = "frames.slider-value-before-bounds", Run = OrderFreeCases.SliderValueBeforeBounds });
            list.Add(new Case { Name = "frames.animated-image-index-before-frames", Run = OrderFreeCases.AnimatedImageIndexBeforeFrames });
            list.Add(new Case { Name = "frames.label-scroll-line-before-text", Run = TextFitCases.ScrollLineBeforeTheText });
            list.Add(new Case { Name = "kit.list-first-before-items", Run = KitCases.ListFirstBeforeItems });
            list.Add(new Case { Name = "frames.row-fits-itself", Run = ContainerSizeCases.RowFitsItself });
            list.Add(new Case { Name = "frames.row-keeps-the-maps-size", Run = ContainerSizeCases.RowKeepsTheMapsSize });
            list.Add(new Case { Name = "frames.column-fits-itself", Run = ContainerSizeCases.ColumnFitsItself });
            list.Add(new Case { Name = "frames.grid-fits-itself", Run = ContainerSizeCases.GridFitsItself });
            list.Add(new Case { Name = "frames.grid-fits-itself-after-columns", Run = ContainerSizeCases.GridFitsItselfAfterColumns });
            list.Add(new Case { Name = "frames.container-size-by-add-is-kept", Run = ContainerSizeCases.SizeGivenByAddIsKept });
            list.Add(new Case { Name = "frames.container-size-to-is-kept", Run = ContainerSizeCases.SizeToIsKept });
            list.Add(new Case { Name = "frames.container-frames-of-no-size-get-a-tiny-size", Run = ContainerSizeCases.FramesOfNoSizeGetATinySize });
            list.Add(new Case { Name = "frames.containers-nest", Run = ContainerSizeCases.ContainersNest });
            list.Add(new Case { Name = "frames.item-buttons-draw-over-a-hidden-hud", Run = PieceResetCases.ItemButtonsDrawOverAHiddenHud });
            list.Add(new Case { Name = "frames.filled-pieces-show-over-a-hidden-hud", Run = PieceResetCases.FilledPiecesShowOverAHiddenHud });
            list.Add(new Case { Name = "frames.piece-button-back-when-frame-ends", Run = PieceResetCases.ButtonBackWhenTheFrameEnds });
            list.Add(new Case { Name = "frames.piece-minimap-back-when-frame-ends", Run = PieceResetCases.MinimapBackWhenTheFrameEnds });
            list.Add(new Case { Name = "frames.piece-two-ties-back-with-the-last", Run = PieceResetCases.TwoTiesBackWithTheLast });
            list.Add(new Case { Name = "frames.piece-portrait-back-when-frame-ends", Run = PieceResetCases.PortraitBackWhenTheFrameEnds });
            list.Add(new Case { Name = "frames.animated-image-plays", Run = AnimatedImageCases.Plays });
            list.Add(new Case { Name = "frames.animated-image-stops-on-the-last", Run = AnimatedImageCases.StopsOnTheLast });
            list.Add(new Case { Name = "frames.animated-image-preloads-first", Run = AnimatedImageCases.PreloadsFirst });
            list.Add(new Case { Name = "frames.animated-image-cleared-frames-stop", Run = AnimatedImageCases.ClearedFramesStop });
            list.Add(new Case { Name = "frames.tween-moves", Run = TweenCases.Moves });
            list.Add(new Case { Name = "frames.tween-eased", Run = TweenCases.Eased });
            list.Add(new Case { Name = "frames.tween-frame-ended-as-faded", Run = TweenCases.FrameEndedAsFaded });
            list.Add(new Case { Name = "frames.tween-new-stops-old", Run = TweenCases.NewStopsOld });
            list.Add(new Case { Name = "frames.tween-stop", Run = TweenCases.Stop });
            list.Add(new Case { Name = "frames.tween-ends-with-frame", Run = TweenCases.EndsWithFrame });
            list.Add(new Case { Name = "frames.tween-no-time", Run = TweenCases.NoTime });
            list.Add(new Case { Name = "frames.tween-size-colour-general", Run = TweenCases.SizeColourAndGeneral });
            list.Add(new Case { Name = "frames.tween-finished-throws", Run = TweenCases.FinishedThrows });
            list.Add(new Case { Name = "frames.tween-after-load", Run = TweenCases.AfterLoad });
            list.Add(new Case { Name = "frames.drag-pick-and-drop", Run = DragCases.PickAndDrop });
            list.Add(new Case { Name = "frames.drag-follows-cursor", Run = DragCases.FollowsCursor });
            list.Add(new Case { Name = "frames.drag-past-the-edge", Run = DragCases.PastTheEdge });
            list.Add(new Case { Name = "frames.drag-other-machine", Run = DragCases.OtherMachine });
            list.Add(new Case { Name = "frames.drag-listen-where-made", Run = DragCases.ListenWhereMade });
            list.Add(new Case { Name = "frames.drag-put-back", Run = DragCases.PutBack });
            list.Add(new Case { Name = "frames.drag-other-frames", Run = DragCases.OtherFrames });
            list.Add(new Case { Name = "frames.drag-two-players", Run = DragCases.TwoPlayers });
            list.Add(new Case { Name = "frames.drag-ended-and-loaded", Run = DragCases.EndedAndLoaded });
            list.Add(new Case { Name = "frames.drag-icons", Run = DragCases.Icons });
            list.Add(new Case { Name = "frames.drag-dropped-throws", Run = DragCases.DroppedThrows });
        }

        /// <summary>Adds the frames package's cases.</summary>
        private static void AddFrames4(List<Case> list)
        {
            list.Add(new Case { Name = "frames.drag-empty-not-picked", Run = DragCases.EmptyNotPicked });
            list.Add(new Case { Name = "kit.window-made", Run = KitCases.WindowMade });
            list.Add(new Case { Name = "kit.themes", Run = KitCases.Themes });
            list.Add(new Case { Name = "kit.close", Run = KitCases.Close });
            list.Add(new Case { Name = "kit.window-group", Run = KitCases.WindowGroupShowsOne });
            list.Add(new Case { Name = "kit.window-escape", Run = KitCases.WindowClosesOnEscape });
            list.Add(new Case { Name = "kit.window-group-lets-go", Run = KitCases.WindowGroupLetsGoOfEnded });
            list.Add(new Case { Name = "kit.body", Run = KitCases.Body });
            list.Add(new Case { Name = "kit.move", Run = KitCases.Move });
            list.Add(new Case { Name = "kit.tabs", Run = KitCases.TabsPages });
            list.Add(new Case { Name = "kit.list", Run = KitCases.List });
            list.Add(new Case { Name = "kit.slots", Run = KitCases.Slots });
            list.Add(new Case { Name = "kit.slot-grid-size-ignores-order", Run = KitCases.SlotGridSizeIgnoresOrder });
            list.Add(new Case { Name = "kit.slots-read-in-local-for", Run = KitCases.SlotsReadInLocalFor });
            list.Add(new Case { Name = "kit.swap-with", Run = KitCases.SwapWith });
            list.Add(new Case { Name = "kit.swap-with-keeps-alpha", Run = KitCases.SwapWithKeepsAlpha });
            list.Add(new Case { Name = "kit.tooltip", Run = KitCases.RichTip });
            list.Add(new Case { Name = "kit.moved-throws", Run = KitCases.MovedThrows });
            list.Add(new Case { Name = "kit.shop", Run = KitWindowCases.Shop });
            list.Add(new Case { Name = "kit.shop-sells", Run = KitWindowCases.ShopSells });
            list.Add(new Case { Name = "kit.shop-tooltip-for", Run = KitWindowCases.ShopTooltipFor });
            list.Add(new Case { Name = "kit.shop-remove-ends-restock", Run = KitWindowCases.ShopRemoveEndsRestock });
            list.Add(new Case { Name = "kit.settings", Run = KitWindowCases.Settings });
            list.Add(new Case { Name = "kit.settings-spoiled", Run = KitWindowCases.SettingsSpoiled });
            list.Add(new Case { Name = "kit.settings-set-from-code", Run = KitWindowCases.SettingsSetFromCode });
            list.Add(new Case { Name = "kit.scoreboard", Run = KitWindowCases.Scoreboard });
            list.Add(new Case { Name = "kit.talents", Run = KitWindowCases.Talents });
            list.Add(new Case { Name = "kit.talent-tabs", Run = KitWindowCases.TalentTabs });
            list.Add(new Case { Name = "kit.talents-learn-from-code", Run = KitWindowCases.TalentsLearnFromCode });
            list.Add(new Case { Name = "kit.talents-by-key", Run = KitWindowCases.TalentsByKey });
            list.Add(new Case { Name = "kit.talents-of-a-player", Run = KitWindowCases.TalentsOfAPlayer });
            list.Add(new Case { Name = "kit.status-bar-follows", Run = KitHudCases.StatusBarFollows });
            list.Add(new Case { Name = "kit.status-bar-only-on-change", Run = KitHudCases.StatusBarOnlyOnChange });
            list.Add(new Case { Name = "kit.unit-frame-shows", Run = KitHudCases.UnitFrameShows });
            list.Add(new Case { Name = "kit.action-button-cooldown", Run = KitHudCases.ActionButtonCooldown });
            list.Add(new Case { Name = "kit.selection-list-drops-hidden", Run = KitClockCases.SelectionListDropsHidden });
            list.Add(new Case { Name = "kit.cooldown-ends-on-the-clock", Run = KitClockCases.CooldownEndsOnTheClock });
            list.Add(new Case { Name = "kit.cooldown-not-early", Run = KitClockCases.CooldownNotEarly });
            list.Add(new Case { Name = "kit.cast-ends-on-the-clock", Run = KitClockCases.CastEndsOnTheClock });
            list.Add(new Case { Name = "kit.cast-not-early", Run = KitClockCases.CastNotEarly });
            list.Add(new Case { Name = "kit.unit-frame-follows-rename", Run = KitClockCases.UnitFrameFollowsRename });
            list.Add(new Case { Name = "kit.unit-frame-name-keeps-maps-text", Run = KitClockCases.UnitFrameNameKeepsMapsText });
            list.Add(new Case { Name = "kit.unit-list-columns-fit", Run = KitClockCases.UnitListColumnsFit });
            list.Add(new Case { Name = "frames.label-outline", Run = FramesRowsCases.LabelOutline });
            list.Add(new Case { Name = "frames.label-without-outline", Run = FramesRowsCases.LabelWithoutOutline });
            list.Add(new Case { Name = "frames.panel-clicked", Run = FramesRowsCases.PanelClicked });
            list.Add(new Case { Name = "frames.menu-end-game-panel", Run = FramesRowsCases.MenuEndGamePanel });
            list.Add(new Case { Name = "frames.find-game-frames", Run = FramesRowsCases.FindGameFrames });
            list.Add(new Case { Name = "kit.action-button-selected", Run = FramesRowsCases.ActionButtonSelected });
            list.Add(new Case { Name = "kit.game-button-follows", Run = GameButtonCases.FollowFillsTheGameButton });
            list.Add(new Case { Name = "kit.game-button-places", Run = GameButtonCases.PlacesAreChecked });
            list.Add(new Case { Name = "kit.game-button-sweep", Run = GameButtonCases.SweepFollowsTheAbilityOnThatPlace });
            list.Add(new Case { Name = "kit.game-button-selection", Run = GameButtonCases.NothingSelectedDrawsNothing });
            list.Add(new Case { Name = "kit.game-button-new-ability-sweep", Run = GameButtonCases.SweepRestartsForANewAbility });
            list.Add(new Case { Name = "kit.game-button-charges", Run = GameButtonCases.ItemButtonShowsCharges });
            list.Add(new Case { Name = "kit.game-button-labels-inside-edge", Run = GameButtonCases.LabelsStayInsideTheSelectedEdge });
            list.Add(new Case { Name = "kit.game-button-empty-command-place", Run = GameButtonCases.EmptyCommandPlaceHidesTheParts });
            list.Add(new Case { Name = "kit.game-button-empty-item-slot", Run = GameButtonCases.EmptyItemSlotHidesTheParts });
            list.Add(new Case { Name = "kit.game-button-corners", Run = GameButtonCases.HotkeyAndSelected });
            list.Add(new Case { Name = "kit.game-button-hides-game-hotkey", Run = GameButtonCases.CommandButtonHidesTheGameHotkey });
            list.Add(new Case { Name = "kit.game-button-hides-game-sweep", Run = GameButtonCases.CommandButtonHidesTheGameSweepOnRequest });
            list.Add(new Case { Name = "kit.game-button-finds-children-made-later", Run = GameButtonCases.ChildrenMadeLaterAreFoundInEitherOrder });
            list.Add(new Case { Name = "kit.game-button-keeps-a-shops-countdown", Run = GameButtonCases.AShopsCountdownStays });
            list.Add(new Case { Name = "kit.game-button-keeps-game-labels", Run = GameButtonCases.KeepGameLabelsLeavesTheLabels });
            list.Add(new Case { Name = "kit.game-button-item-right-at-first-read", Run = GameButtonCases.ItemButtonIsRightAtItsFirstRead });
            list.Add(new Case { Name = "kit.game-button-hides-game-charges", Run = GameButtonCases.ItemButtonHidesTheGameChargesAndHotkey });
            list.Add(new Case { Name = "kit.game-button-gives-game-children-back", Run = GameButtonCases.EndingGivesTheGameChildrenBack });
            list.Add(new Case { Name = "kit.game-button-hides-on-own-machine", Run = GameButtonCases.OnlyThePlayersMachineHidesTheGameChildren });
            list.Add(new Case { Name = "kit.cast-bar-runs", Run = KitHudCases.CastBarRuns });
            list.Add(new Case { Name = "kit.cast-bar-channels-and-stops", Run = KitHudCases.CastBarChannelsAndStops });
            list.Add(new Case { Name = "kit.cast-bar-follows", Run = KitHudCases.CastBarFollows });
            list.Add(new Case { Name = "kit.buff-row-shows", Run = KitHudCases.BuffRowShows });
            list.Add(new Case { Name = "kit.selection-list-follows", Run = KitHudCases.SelectionListFollows });
            list.Add(new Case { Name = "kit.select-hidden-keeps-selection", Run = KitHudCases.SelectHiddenKeepsSelection });
            list.Add(new Case { Name = "kit.selection-list-entry", Run = KitHudCases.SelectionListEntry });
            list.Add(new Case { Name = "kit.round-portrait", Run = KitPartyCases.RoundPortrait });
            list.Add(new Case { Name = "kit.on-shown", Run = KitPartyCases.OnShown });
            list.Add(new Case { Name = "kit.clickable", Run = KitPartyCases.Clickable });
            list.Add(new Case { Name = "kit.pet-frame-follows", Run = KitPartyCases.PetFrameFollows });
            list.Add(new Case { Name = "kit.unit-list-follows-list", Run = KitPartyCases.UnitListFollowsList });
            list.Add(new Case { Name = "kit.unit-list-follows-player", Run = KitPartyCases.UnitListFollowsPlayer });
            list.Add(new Case { Name = "kit.cluster-places-minimap", Run = KitClusterCases.PlacesMinimap });
            list.Add(new Case { Name = "kit.cluster-after-load", Run = KitClusterCases.AfterLoad });
            list.Add(new Case { Name = "kit.cluster-follows-resources", Run = KitClusterCases.FollowsResources });
            list.Add(new Case { Name = "kit.cluster-shows-minimap", Run = KitClusterCases.ShowsMinimap });
            list.Add(new Case { Name = "kit.cluster-other-player", Run = KitClusterCases.OtherPlayer });
            list.Add(new Case { Name = "fdf.child-found", Run = FdfCases.ChildFound });
            list.Add(new Case { Name = "fdf.found-not-pooled", Run = FdfCases.FoundNotPooled });
            list.Add(new Case { Name = "fdf.child-refused", Run = FdfCases.ChildRefused });
            list.Add(new Case { Name = "fdf.child-makes-its-own", Run = FdfCases.ChildMakesItsOwn });
            list.Add(new Case { Name = "fdf.found-label-lets-clicks-through", Run = FdfCases.FoundLabelLetsClicksThrough });
            list.Add(new Case { Name = "fdf.ended-part-refused", Run = FdfCases.EndedPartRefused });
        }

        /// <summary>Adds the cases of auto position with moved HUD pieces and letterboxes (J215), apart from AddFrames, which is near Lua's limit of 200 locals in a function.</summary>
        private static void AddAutoPosition(List<Case> list)
        {
            list.Add(new Case { Name = "hud.auto-position-minimap", Run = AutoPositionCases.Minimap });
            list.Add(new Case { Name = "hud.auto-position-cluster", Run = AutoPositionCases.Cluster });
            list.Add(new Case { Name = "hud.auto-position-command-button", Run = AutoPositionCases.CommandButton });
            list.Add(new Case { Name = "hud.auto-position-item-button", Run = AutoPositionCases.ItemButton });
            list.Add(new Case { Name = "hud.auto-position-selection-icons", Run = AutoPositionCases.SelectionIcons });
            list.Add(new Case { Name = "hud.auto-position-portrait", Run = AutoPositionCases.Portrait });
            list.Add(new Case { Name = "hud.auto-position-portrait-and-minimap", Run = AutoPositionCases.PortraitAndMinimap });
            list.Add(new Case { Name = "hud.auto-position-first-moved-in-letterbox", Run = AutoPositionCases.FirstMovedInLetterbox });
            list.Add(new Case { Name = "hud.auto-position-portrait-first-filled-in-letterbox", Run = AutoPositionCases.PortraitFirstFilledInLetterbox });
            list.Add(new Case { Name = "hud.auto-position-nothing-moved", Run = AutoPositionCases.NothingMoved });
            list.Add(new Case { Name = "hud.auto-position-scaled-minimap-and-moved-button", Run = AutoPositionCases.ScaledMinimapAndMovedButton });
            list.Add(new Case { Name = "hud.auto-position-no-letterbox-here", Run = AutoPositionCases.NoLetterboxHere });
            list.Add(new Case { Name = "hud.auto-position-other-letterbox-in-this", Run = AutoPositionCases.OtherLetterboxInThis });
            list.Add(new Case { Name = "hud.auto-position-two-in-a-row", Run = AutoPositionCases.TwoInARow });
            list.Add(new Case { Name = "hud.auto-position-replaced", Run = AutoPositionCases.Replaced });
            list.Add(new Case { Name = "hud.auto-position-skipped-at-once", Run = AutoPositionCases.SkippedAtOnce });
            list.Add(new Case { Name = "hud.auto-position-frame-ended", Run = AutoPositionCases.FrameEnded });
            list.Add(new Case { Name = "frames.load-auto-position-in-letterbox", Run = AutoPositionCases.LoadInLetterbox });
            list.Add(new Case { Name = "frames.load-auto-position-in-letterbox-portrait", Run = AutoPositionCases.LoadInLetterboxWithPortrait });
            list.Add(new Case { Name = "frames.load-auto-position-in-fade-back", Run = AutoPositionCases.LoadInFadeBack });
            list.Add(new Case { Name = "frames.load-auto-position-after-letterbox", Run = AutoPositionCases.LoadAfterLetterbox });
            list.Add(new Case { Name = "frames.load-auto-position-frame-ended", Run = AutoPositionCases.LoadWithFrameEnded });
            list.Add(new Case { Name = "frames.load-auto-position-then-cinematic", Run = AutoPositionCases.CinematicAfterLoad });
            list.Add(new Case { Name = "hud.auto-position-installed-again", Run = AutoPositionCases.InstalledAgain });
        }

        /// <summary>Adds the cases of the HUD and the frames over the minimap through a letterbox (J216, J214), and of a view of the HUD first used inside Local.For (J218), apart from AddFrames, which is near Lua's limit of 200 locals in a function.</summary>
        private static void AddLetterbox(List<Case> list)
        {
            list.Add(new Case { Name = "hud.first-used-in-local-for", Run = HudCases.FirstUsedInLocalFor });
            list.Add(new Case { Name = "hud.first-used-in-another-order", Run = HudCases.FirstUsedInAnotherOrder });
            list.Add(new Case { Name = "frames.load-first-used-in-local-for", Run = FramesLoadCases.FirstUsedInLocalFor });
            list.Add(new Case { Name = "frames.load-nothing-used", Run = FramesLoadCases.NothingUsed });
            list.Add(new Case { Name = "hud.cinematic-one-player-in-step", Run = HudCases.CinematicForOnePlayerInStep });
            list.Add(new Case { Name = "hud.cinematic-other-player-in-step", Run = HudCases.CinematicForOtherPlayerInStep });
            list.Add(new Case { Name = "hud.cinematic-everyone-in-step", Run = HudCases.CinematicForEveryoneInStep });
            list.Add(new Case { Name = "hud.cinematics-overlap-in-step", Run = HudCases.CinematicsOverlapInStep });
            list.Add(new Case { Name = "hud.cinematic-change-timers", Run = HudCases.CinematicChangeTimers });
            list.Add(new Case { Name = "hud.cinematic-keeps-minimap-alpha", Run = HudCases.CinematicKeepsMinimapAlpha });
            list.Add(new Case { Name = "hud.fake-letterbox-fade", Run = HudCases.FadeAsRead });
            list.Add(new Case { Name = "hud.minimap-frames-wait-for-fade", Run = HudCases.MinimapFramesWaitForFade });
            list.Add(new Case { Name = "hud.portrait-frames-show-with-own-alpha", Run = HudCases.PortraitFramesShowWithOwnAlpha });
            list.Add(new Case { Name = "hud.minimap-frames-changed-in-fade", Run = HudCases.MinimapFramesChangedInFade });
            list.Add(new Case { Name = "hud.letterbox-in-fade", Run = HudCases.LetterboxInFade });
            list.Add(new Case { Name = "frames.load-in-fade-back", Run = FramesLoadCases.InFadeBack });
            list.Add(new Case { Name = "hud.cinematic-keeps-portrait-alpha", Run = HudCases.CinematicKeepsPortraitAlpha });
            list.Add(new Case { Name = "hud.cinematic-keeps-alpha-set-during", Run = HudCases.CinematicKeepsAlphaSetDuring });
            list.Add(new Case { Name = "hud.cinematics-in-a-row-keep-minimap-alpha", Run = HudCases.CinematicsInARowKeepMinimapAlpha });
            list.Add(new Case { Name = "hud.cinematic-keeps-minimap-alpha-one-player", Run = HudCases.CinematicKeepsMinimapAlphaForOnePlayer });
            list.Add(new Case { Name = "hud.other-letterbox-delays-no-minimap-alpha", Run = HudCases.OtherLetterboxDelaysNoMinimapAlpha });
            list.Add(new Case { Name = "hud.minimap-alpha-once-a-step", Run = HudCases.MinimapAlphaOnceAStep });
            list.Add(new Case { Name = "frames.load-in-letterbox", Run = FramesLoadCases.InLetterbox });
            list.Add(new Case { Name = "kit.cluster-after-letterbox", Run = KitClusterCases.AfterLetterbox });
        }

        /// <summary>Adds the cases of the minimap scaled in its own place (J213), apart from AddFrames, which is near Lua's limit of 200 locals in a function.</summary>
        private static void AddScaledMinimap(List<Case> list)
        {
            list.Add(new Case { Name = "hud.minimap-scaled-in-place", Run = HudCases.MinimapScaledInPlace });
            list.Add(new Case { Name = "hud.minimap-scaled-hidden-and-busy", Run = HudCases.MinimapScaledHiddenAndBusy });
            list.Add(new Case { Name = "hud.minimap-scaled-through-cinematic", Run = HudCases.MinimapScaledThroughCinematic });
            list.Add(new Case { Name = "hud.minimap-scaled-then-moved", Run = HudCases.MinimapScaledThenMoved });
            list.Add(new Case { Name = "frames.load-scaled-minimap", Run = FramesLoadCases.ScaledMinimap });
        }

        /// <summary>Adds the cases of a theme on every kit part (J64, J84, J63, J70, J110), apart from AddFrames, which is near Lua's limit of 200 locals.</summary>
        private static void AddKitTheme(List<Case> list)
        {
            list.Add(new Case { Name = "kit.theme-parts-take-their-own", Run = KitThemeCases.PartsTakeTheirOwn });
            list.Add(new Case { Name = "kit.theme-other-parts", Run = KitThemeCases.OtherParts });
            list.Add(new Case { Name = "kit.theme-bar-keeps-map-texture", Run = KitThemeCases.BarKeepsMapTexture });
            list.Add(new Case { Name = "kit.theme-close-button", Run = KitThemeCases.CloseButton });
            list.Add(new Case { Name = "kit.theme-list-when-made", Run = KitThemeCases.ListThemeWhenMade });
            list.Add(new Case { Name = "kit.theme-talent-tips", Run = KitThemeCases.TalentTipsTakeWindowTheme });
            list.Add(new Case { Name = "kit.theme-window-place", Run = KitThemeCases.WindowsStandWhereTheThemeSays });
        }

        /// <summary>Adds the kit's tree cases (J89, J110), apart from AddFrames, which is near Lua's limit of 200 locals.</summary>
        private static void AddKitTree(List<Case> list)
        {
            list.Add(new Case { Name = "kit.tree-lays", Run = KitTreeCases.Lays });
            list.Add(new Case { Name = "kit.tree-lines", Run = KitTreeCases.Lines });
            list.Add(new Case { Name = "kit.tree-lines-go-round", Run = KitTreeCases.LinesGoRound });
            list.Add(new Case { Name = "kit.tree-marks", Run = KitTreeCases.Marks });
            list.Add(new Case { Name = "kit.talent-lines", Run = KitTreeCases.TalentLines });
            list.Add(new Case { Name = "kit.talent-tooltips", Run = KitTreeCases.TalentTooltips });
            list.Add(new Case { Name = "kit.talent-insets", Run = KitTreeCases.TalentInsets });
        }

        /// <summary>Adds the kit's stat cases, apart from AddFrames, which is near Lua's limit of 200 locals.</summary>
        private static void AddKitStats(List<Case> list)
        {
            list.Add(new Case { Name = "kit.stat-bar-follows-stats", Run = KitStatCases.StatBarFollowsStats });
            list.Add(new Case { Name = "kit.stat-bar-follows-one-thing", Run = KitStatCases.StatBarFollowsOneThing });
            list.Add(new Case { Name = "kit.overlay-on-life", Run = KitStatCases.OverlayOnLife });
            list.Add(new Case { Name = "kit.overlay-on-stat-bar", Run = KitStatCases.OverlayOnStatBar });
            list.Add(new Case { Name = "kit.experience-bar", Run = KitStatCases.ExperienceBar });
            list.Add(new Case { Name = "kit.stat-list-rows", Run = KitStatCases.StatListRows });
            list.Add(new Case { Name = "kit.stat-list-tooltip", Run = KitStatCases.StatListTooltip });
            list.Add(new Case { Name = "kit.unit-frame-stats", Run = KitStatCases.UnitFrameStats });
            list.Add(new Case { Name = "kit.stat-bar-unit-removed", Run = KitStatCases.StatBarUnitRemoved });
            list.Add(new Case { Name = "kit.vital-bars-dead-unit", Run = KitStatCases.VitalBarsDeadUnit });
            list.Add(new Case { Name = "kit.stat-list-left-out-changes", Run = KitStatCases.StatListLeftOutChanges });
            list.Add(new Case { Name = "kit.stat-list-large-number", Run = KitStatCases.StatListLargeNumber });
        }

        /// <summary>Adds the special effect cases.</summary>
        private static void AddEffects(List<Case> list)
        {
            list.Add(new Case { Name = "effects.create", Run = EffectCases.Create });
            list.Add(new Case { Name = "effects.end-plays-death", Run = EffectCases.EndPlaysDeath });
            list.Add(new Case { Name = "effects.end-at-once", Run = EffectCases.EndAtOnce });
            list.Add(new Case { Name = "effects.scope-end", Run = EffectCases.ScopeEnd });
            list.Add(new Case { Name = "effects.ended-scope", Run = EffectCases.EndedScope });
            list.Add(new Case { Name = "effects.place", Run = EffectCases.Place });
            list.Add(new Case { Name = "effects.height-follows-ground", Run = EffectCases.HeightFollowsGround });
            list.Add(new Case { Name = "effects.place-at", Run = EffectCases.PlaceAt });
            list.Add(new Case { Name = "effects.after-end", Run = EffectCases.AfterEnd });
            list.Add(new Case { Name = "effects.facing-wraps", Run = EffectCases.FacingWraps });
            list.Add(new Case { Name = "effects.on-unit-ended-scope", Run = EffectCases.OnUnitEndedScope });
            list.Add(new Case { Name = "effects.facing", Run = EffectCases.Facing });
            list.Add(new Case { Name = "effects.scale", Run = EffectCases.Scale });
            list.Add(new Case { Name = "effects.animations", Run = EffectCases.Animations });
            list.Add(new Case { Name = "effects.animation-by-type", Run = EffectCases.AnimationByType });
            list.Add(new Case { Name = "effects.animation-speed", Run = EffectCases.AnimationSpeed });
            list.Add(new Case { Name = "effects.tint", Run = EffectCases.Tint });
            list.Add(new Case { Name = "effects.tint-for", Run = EffectCases.TintFor });
            list.Add(new Case { Name = "effects.team-color", Run = EffectCases.TeamColor });
            list.Add(new Case { Name = "effects.on-unit", Run = EffectCases.OnUnit });
            list.Add(new Case { Name = "effects.at-point-has-no-unit", Run = EffectCases.AtPointHasNoUnit });
            list.Add(new Case { Name = "effects.ends-with-unit", Run = EffectCases.EndsWithUnit });
            list.Add(new Case { Name = "weather.whole-map", Run = LookCases.WeatherWholeMap });
            list.Add(new Case { Name = "weather.rect-ends", Run = LookCases.WeatherRectEnds });
            list.Add(new Case { Name = "weather.shown-to-other", Run = LookCases.WeatherShownToOther });
            list.Add(new Case { Name = "lightning.points", Run = LookCases.LightningPoints });
            list.Add(new Case { Name = "lightning.follows", Run = LookCases.LightningFollows });
            list.Add(new Case { Name = "lightning.ends-with-unit", Run = LookCases.LightningEndsWithUnit });
            list.Add(new Case { Name = "lightning.play-once", Run = LookCases.LightningPlayOnce });
            list.Add(new Case { Name = "lightning.colour", Run = LookCases.LightningColour });
            list.Add(new Case { Name = "lightning.after-load", Run = LookCases.LightningAfterLoad });
            list.Add(new Case { Name = "world-image.basics", Run = LookCases.WorldImageBasics });
            list.Add(new Case { Name = "world-image.size", Run = LookCases.WorldImageSize });
            list.Add(new Case { Name = "world-image.shown-to", Run = LookCases.WorldImageShownTo });
            list.Add(new Case { Name = "vision.modifiers", Run = LookCases.VisionModifiers });
            list.Add(new Case { Name = "vision.newest-wins", Run = LookCases.VisionNewestWins });
            list.Add(new Case { Name = "vision.apart-adds-alone", Run = LookCases.VisionApartAddsAlone });
            list.Add(new Case { Name = "vision.chain-keeps-order", Run = LookCases.VisionChainKeepsOrder });
            list.Add(new Case { Name = "vision.fog-toggles", Run = LookCases.FogToggles });
            list.Add(new Case { Name = "minimap.pings", Run = LookCases.Pings });
            list.Add(new Case { Name = "minimap.icon-at-place", Run = LookCases.IconAtPlace });
            list.Add(new Case { Name = "minimap.icon-on-unit", Run = LookCases.IconOnUnit });
            list.Add(new Case { Name = "effects.unit-swept", Run = EffectCases.UnitSwept });
            list.Add(new Case { Name = "effects.unit-is-scope", Run = EffectCases.UnitIsScope });
            list.Add(new Case { Name = "effects.on-gone-unit", Run = EffectCases.OnGoneUnit });
            list.Add(new Case { Name = "effects.play-once", Run = EffectCases.PlayOnce });
            list.Add(new Case { Name = "effects.play-once-on-unit", Run = EffectCases.PlayOnceOnUnit });
            list.Add(new Case { Name = "effects.shown-to", Run = EffectCases.ShownTo });
            list.Add(new Case { Name = "effects.shown-to-other", Run = EffectCases.ShownToOther });
        }

        /// <summary>Adds the floating text cases.</summary>
        private static void AddFloatingText(List<Case> list)
        {
            list.Add(new Case { Name = "floating-text.create", Run = FloatingTextCases.Create });
            list.Add(new Case { Name = "floating-text.sets", Run = FloatingTextCases.Sets });
            list.Add(new Case { Name = "floating-text.pop", Run = FloatingTextCases.Pop });
            list.Add(new Case { Name = "floating-text.duration-and-fade", Run = FloatingTextCases.DurationAndFade });
            list.Add(new Case { Name = "floating-text.scope-end", Run = FloatingTextCases.ScopeEnd });
            list.Add(new Case { Name = "floating-text.ended-scope", Run = FloatingTextCases.EndedScope });
            list.Add(new Case { Name = "floating-text.on-unit-follows", Run = FloatingTextCases.OnUnitFollows });
            list.Add(new Case { Name = "floating-text.hidden-from-unseen", Run = FloatingTextCases.HiddenFromUnseen });
            list.Add(new Case { Name = "floating-text.hidden-in-transport", Run = FloatingTextCases.HiddenInTransport });
            list.Add(new Case { Name = "floating-text.ends-with-unit", Run = FloatingTextCases.EndsWithUnit });
            list.Add(new Case { Name = "floating-text.shown-to", Run = FloatingTextCases.ShownTo });
            list.Add(new Case { Name = "floating-text.set-visible", Run = FloatingTextCases.SetVisible });
            list.Add(new Case { Name = "floating-text.set-visible-on-unit", Run = FloatingTextCases.SetVisibleOnUnit });
            list.Add(new Case { Name = "floating-text.hidden-alpha", Run = FloatingTextCases.HiddenAlpha });
            list.Add(new Case { Name = "floating-text.effect", Run = FloatingTextCases.Effect });
        }

        /// <summary>Adds the cases of the core's ground tiles.</summary>
        private static void AddGroundTiles(List<Case> list)
        {
            list.Add(new Case { Name = "tiles.read-and-paint", Run = TileCases.ReadAndPaint });
            list.Add(new Case { Name = "tiles.shape-and-area", Run = TileCases.ShapeAndArea });
            list.Add(new Case { Name = "tiles.retile-in-steps", Run = TileCases.RetileInSteps });
            list.Add(new Case { Name = "tiles.retile-rect-and-end", Run = TileCases.RetileRectAndEnd });
        }

        /// <summary>Adds the sound and music cases.</summary>
        private static void AddSounds(List<Case> list)
        {
            list.Add(new Case { Name = "sounds.play-once", Run = SoundCases.PlayOnce });
            list.Add(new Case { Name = "sounds.heard-by", Run = SoundCases.HeardBy });
            list.Add(new Case { Name = "sounds.from-label", Run = SoundCases.FromLabel });
            list.Add(new Case { Name = "sounds.from-label-heard-by-and-ended", Run = SoundCases.FromLabelHeardByAndEnded });
            list.Add(new Case { Name = "sounds.held-fades", Run = SoundCases.HeldFades });
            list.Add(new Case { Name = "sounds.stop-at-once", Run = SoundCases.StopAtOnce });
            list.Add(new Case { Name = "sounds.on-unit", Run = SoundCases.OnUnit });
            list.Add(new Case { Name = "sounds.music", Run = SoundCases.PlaysMusic });
            list.Add(new Case { Name = "sounds.music-shuffle-heard-by", Run = SoundCases.MusicShuffleHeardBy });
            list.Add(new Case { Name = "sounds.music-playlist-loops", Run = SoundCases.MusicPlaylistLoops });
            list.Add(new Case { Name = "sounds.music-replaced-and-stopped", Run = SoundCases.MusicReplacedAndStopped });
            list.Add(new Case { Name = "sounds.music-missing-file", Run = SoundCases.MusicMissingFile });
            list.Add(new Case { Name = "sounds.music-label", Run = SoundCases.MusicLabel });
            list.Add(new Case { Name = "sounds.music-play-once", Run = SoundCases.MusicPlayOnce });
        }

        /// <summary>Adds the quest, cinematic and transmission cases.</summary>
        private static void AddQuestsAndCinematics(List<Case> list)
        {
            list.Add(new Case { Name = "quests.create", Run = QuestCases.Create });
            list.Add(new Case { Name = "quests.complete-and-fail", Run = QuestCases.CompleteAndFail });
            list.Add(new Case { Name = "quests.requirements", Run = QuestCases.Requirements });
            list.Add(new Case { Name = "quests.undiscovered", Run = QuestCases.Undiscovered });
            list.Add(new Case { Name = "quests.shown-to", Run = QuestCases.ShownTo });
            list.Add(new Case { Name = "quests.ends-with-scope", Run = QuestCases.EndsWithScope });
            list.Add(new Case { Name = "cinematics.start-hidden-reveal", Run = CinematicCases.StartHiddenReveal });
            list.Add(new Case { Name = "cinematics.scene-runs", Run = CinematicCases.SceneRuns });
            list.Add(new Case { Name = "cinematics.esc-skips-when-all-pressed", Run = CinematicCases.EscSkipsWhenAllPressed });
            list.Add(new Case { Name = "cinematics.not-skippable", Run = CinematicCases.NotSkippable });
            list.Add(new Case { Name = "cinematics.shown-to", Run = CinematicCases.ShownTo });
            list.Add(new Case { Name = "cinematics.one-at-a-time", Run = CinematicCases.OneAtATime });
            list.Add(new Case { Name = "cinematics.fades", Run = CinematicCases.Fades });
            list.Add(new Case { Name = "cinematics.game-fades", Run = CinematicCases.GameFades });
            list.Add(new Case { Name = "cinematics.player-fades", Run = CinematicCases.PlayerFades });
            list.Add(new Case { Name = "cinematics.fades-share-one-filter", Run = CinematicCases.FadesShareOneFilter });
            list.Add(new Case { Name = "cinematics.end-leaves-newer-fade", Run = CinematicCases.EndLeavesNewerFade });
            list.Add(new Case { Name = "cinematics.scene-throws", Run = CinematicCases.SceneThrows });
            list.Add(new Case { Name = "cinematics.skip-ends-line", Run = CinematicCases.SkipEndsLine });
            list.Add(new Case { Name = "cinematics.press-that-starts-it", Run = CinematicCases.PressThatStartsIt });
            list.Add(new Case { Name = "cinematics.line-over-when-resumed", Run = CinematicCases.LineOverWhenResumed });
            list.Add(new Case { Name = "cinematics.line-waits-for-letterbox", Run = CinematicCases.LineWaitsForLetterbox });
            list.Add(new Case { Name = "transmissions.voice", Run = CinematicCases.TransmissionVoice });
            list.Add(new Case { Name = "cinematics.hides-over-frames", Run = CinematicCases.HidesOverFrames });
        }

        /// <summary>Adds the multiboard, leaderboard, dialog and timer window cases.</summary>
        private static void AddBoardsAndDialogs(List<Case> list)
        {
            list.Add(new Case { Name = "boards.cells", Run = BoardCases.Cells });
            list.Add(new Case { Name = "boards.rows", Run = BoardCases.Rows });
            list.Add(new Case { Name = "boards.discarded-cell-writes-nothing", Run = BoardCases.DiscardedCellWritesNothing });
            list.Add(new Case { Name = "boards.newest", Run = BoardCases.Newest });
            list.Add(new Case { Name = "boards.shown-to", Run = BoardCases.ShownTo });
            list.Add(new Case { Name = "boards.tooltips", Run = BoardCases.Tooltips });
            list.Add(new Case { Name = "boards.leaderboards", Run = BoardCases.Leaderboards });
            list.Add(new Case { Name = "boards.leaderboard-limit", Run = BoardCases.LeaderboardLimit });
            list.Add(new Case { Name = "dialogs.click", Run = BoardCases.Dialogs });
            list.Add(new Case { Name = "dialogs.queue", Run = BoardCases.DialogQueue });
            list.Add(new Case { Name = "dialogs.answered-by-code", Run = BoardCases.DialogClick });
            list.Add(new Case { Name = "dialogs.ends", Run = BoardCases.DialogEnds });
            list.Add(new Case { Name = "timer-windows.counts", Run = BoardCases.TimerWindowCounts });
            list.Add(new Case { Name = "timer-windows.repeats", Run = BoardCases.TimerWindowRepeats });
            list.Add(new Case { Name = "timer-windows.follows-end", Run = BoardCases.TimerWindowFollowsEnd });
            list.Add(new Case { Name = "timer-windows.scope", Run = BoardCases.TimerWindowScope });
            list.Add(new Case { Name = "timer-windows.shown-to", Run = BoardCases.TimerWindowShownTo });
            list.Add(new Case { Name = "timer-windows.settings", Run = BoardCases.TimerWindowSettings });
            list.Add(new Case { Name = "timer-windows.hides", Run = BoardCases.TimerWindowHides });
            list.Add(new Case { Name = "timer-windows.right-end", Run = BoardCases.TimerWindowRightEnd });
            list.Add(new Case { Name = "timer-windows.title-while-hidden", Run = BoardCases.TimerWindowTitleWhileHidden });
            list.Add(new Case { Name = "timer-windows.ends-hidden", Run = BoardCases.TimerWindowEndsHidden });
            list.Add(new Case { Name = "timer-windows.same-visible", Run = BoardCases.TimerWindowSameVisible });
            list.Add(new Case { Name = "timer-windows.hidden-past-end", Run = BoardCases.TimerWindowHiddenPastItsEnd });
        }

        /// <summary>The spell framework's cases (decision 225).</summary>
        private static void AddSpells(List<Case> list)
        {
            list.Add(new Case { Name = "spells.casting-before-effect", Run = SpellCases.CastingBeforeEffect });
            list.Add(new Case { Name = "spells.effect-keeps-the-target", Run = SpellCases.EffectKeepsTheTarget });
            list.Add(new Case { Name = "spells.refused-stops-and-shows", Run = SpellCases.RefusedStopsAndShows });
            list.Add(new Case { Name = "spells.refused-empty-shows-nothing", Run = SpellCases.RefusedEmptyShowsNothing });
            list.Add(new Case { Name = "spells.stopped-before-effect", Run = SpellCases.StoppedBeforeEffect });
            list.Add(new Case { Name = "spells.finished-before-end", Run = SpellCases.FinishedBeforeEnd });
            list.Add(new Case { Name = "spells.stopped-is-not-finished", Run = SpellCases.StoppedIsNotFinished });
            list.Add(new Case { Name = "spells.cast-says-how-it-ended", Run = SpellCases.CastSaysHowItEnded });
            list.Add(new Case { Name = "spells.cast-and-channel-seconds", Run = SpellCases.CastAndChannelSeconds });
            list.Add(new Case { Name = "spells.finished-listens", Run = SpellCases.FinishedListens });
            list.Add(new Case { Name = "spells.cooldown-and-mana", Run = SpellCases.CooldownAndMana });
            list.Add(new Case { Name = "spells.cooldown-of-missing-ability", Run = SpellCases.CooldownOfMissingAbility });
        }

        /// <summary>Adds the stat and score cases.</summary>
        private static void AddStatsAndScores(List<Case> list)
        {
            list.Add(new Case { Name = "stats.own", Run = StatCases.Own });
            list.Add(new Case { Name = "stats.refused", Run = StatCases.Refused });
            list.Add(new Case { Name = "stats.green", Run = StatCases.Green });
            list.Add(new Case { Name = "stats.numbers", Run = StatCases.Numbers });
            list.Add(new Case { Name = "stats.move-speed-member", Run = StatCases.MoveSpeedMember });
            list.Add(new Case { Name = "stats.limits", Run = StatCases.Limits });
            list.Add(new Case { Name = "stats.capped-by", Run = StatCases.CappedBy });
            list.Add(new Case { Name = "stats.links-in-scope", Run = StatCases.LinksInScope });
            list.Add(new Case { Name = "stats.named", Run = StatCases.Named });
            list.Add(new Case { Name = "stats.bases", Run = StatCases.Bases });
            list.Add(new Case { Name = "stats.stages", Run = StatCases.Stages });
            list.Add(new Case { Name = "stats.game-stages", Run = StatCases.GameStages });
            list.Add(new Case { Name = "stats.change", Run = StatCases.Change });
            list.Add(new Case { Name = "stats.reset-least-announces", Run = StatCases.ResetLeastAnnounces });
            list.Add(new Case { Name = "stats.stacking-strongest", Run = StatCases.StackingStrongest });
            list.Add(new Case { Name = "stats.stacking-rules", Run = StatCases.StackingRules });
            list.Add(new Case { Name = "stats.reading", Run = StatCases.Reading });
            list.Add(new Case { Name = "stats.ready-made", Run = StatCases.ReadyMade });
            list.Add(new Case { Name = "stats.buff-refresh", Run = StatCases.BuffRefresh });
            list.Add(new Case { Name = "stats.buff-strongest", Run = StatCases.BuffStrongest });
            list.Add(new Case { Name = "scores.count", Run = StatCases.Scores });
        }

        /// <summary>Adds the stat engine's cases: change reactions, stats from stats, a game stat's ownership, a hero's level-up and life's percent.</summary>
        private static void AddStatsEngine(List<Case> list)
        {
            list.Add(new Case { Name = "stats.reactions", Run = StatCases.Reactions });
            list.Add(new Case { Name = "stats.nested", Run = StatCases.Nested });
            list.Add(new Case { Name = "stats.from", Run = StatCases.FromStats });
            list.Add(new Case { Name = "stats.from-game", Run = StatCases.FromGame });
            list.Add(new Case { Name = "stats.ownership", Run = StatCases.Ownership });
            list.Add(new Case { Name = "stats.level-up", Run = StatCases.LevelUp });
            list.Add(new Case { Name = "stats.attribute-follows", Run = StatCases.AttributeFollows });
            list.Add(new Case { Name = "stats.keeps-percent", Run = StatCases.KeepsPercent });
            list.Add(new Case { Name = "stats.owned-most-through-level", Run = StatCases.OwnedMostThroughLevel });
            list.Add(new Case { Name = "stats.named-ready", Run = StatCases.NamedReady });
            list.Add(new Case { Name = "stats.steps", Run = StatCases.Steps });
            list.Add(new Case { Name = "stats.step-keeping", Run = StatCases.StepKeeping });
            list.Add(new Case { Name = "stats.below-zero", Run = StatCases.BelowZero });
        }

        /// <summary>Adds the cases for saving stats, a base by text and the data recipe.</summary>
        private static void AddStatsSaving(List<Case> list)
        {
            list.Add(new Case { Name = "stats.save-unit", Run = StatSaveCases.RoundTripUnit });
            list.Add(new Case { Name = "stats.save-player", Run = StatSaveCases.RoundTripPlayer });
            list.Add(new Case { Name = "stats.save-restore-twice", Run = StatSaveCases.RestoreTwice });
            list.Add(new Case { Name = "stats.save-short-and-long", Run = StatSaveCases.ShortAndLong });
            list.Add(new Case { Name = "stats.save-through-class", Run = StatSaveCases.ThroughSave });
            list.Add(new Case { Name = "stats.base-by-text", Run = StatSaveCases.BaseByText });
            list.Add(new Case { Name = "stats.data-recipe", Run = StatSaveCases.DataRecipe });
        }

        /// <summary>Adds the cases for the 3.0 bag and equipment slots (decision 215).</summary>
        private static void AddInventory(List<Case> list)
        {
            list.Add(new Case { Name = "inventory.equip-and-unequip", Run = InventoryCases.EquipAndUnequip });
            list.Add(new Case { Name = "inventory.equip-from-slots", Run = InventoryCases.EquipFromSlots });
            list.Add(new Case { Name = "inventory.by-hand", Run = InventoryCases.ByHand });
            list.Add(new Case { Name = "inventory.no-slots", Run = InventoryCases.NoSlots });
            list.Add(new Case { Name = "inventory.equip-needs-both-abilities", Run = InventoryCases.EquipNeedsBothAbilities });
            list.Add(new Case { Name = "inventory.replace-carries-gear", Run = InventoryCases.ReplaceCarriesGear });
            list.Add(new Case { Name = "inventory.death-drop", Run = InventoryCases.DeathDrop });
        }

        /// <summary>Adds the cases for shops (decision 214).</summary>
        private static void AddShops(List<Case> list)
        {
            list.Add(new Case { Name = "shops.sale-reactions", Run = ShopCases.SaleReactions });
            list.Add(new Case { Name = "shops.unknown-shop", Run = ShopCases.UnknownShop });
            list.Add(new Case { Name = "shops.stock", Run = ShopCases.Stock });
            list.Add(new Case { Name = "shops.map-hears-items", Run = ShopCases.MapHearsItems });
            list.Add(new Case { Name = "shops.map-hears-powerup", Run = ShopCases.MapHearsPowerup });
            list.Add(new Case { Name = "shops.buy-item", Run = ShopCases.BuyItem });
            list.Add(new Case { Name = "shops.buy-refused", Run = ShopCases.BuyRefused });
            list.Add(new Case { Name = "shops.buy-first-made", Run = ShopCases.BuyFirstMade });
            list.Add(new Case { Name = "shops.buy-added-and-hire", Run = ShopCases.BuyAddedAndHire });
        }

        /// <summary>Adds the cases for research (decision 213).</summary>
        private static void AddResearch(List<Case> list)
        {
            list.Add(new Case { Name = "research.levels-in-order", Run = ResearchCases.LevelsInOrder });
            list.Add(new Case { Name = "research.set-inside-runs-in-order", Run = ResearchCases.SetInsideRunsInOrder });
            list.Add(new Case { Name = "research.lowered-inside-stops", Run = ResearchCases.LoweredInsideStops });
            list.Add(new Case { Name = "research.game-research", Run = ResearchCases.GameResearch });
            list.Add(new Case { Name = "research.fake-controls", Run = ResearchCases.FakeControls });
            list.Add(new Case { Name = "research.plain-upgrade", Run = ResearchCases.PlainUpgrade });
        }

        /// <summary>Adds the cases for construction and training (J55), deliveries (J109) and what a player spent (J86).</summary>
        private static void AddConstruction(List<Case> list)
        {
            list.Add(new Case { Name = "construction.reaction-order", Run = ConstructionCases.ReactionOrder });
            list.Add(new Case { Name = "construction.plain-building-taken-in", Run = ConstructionCases.PlainBuildingTakenIn });
            list.Add(new Case { Name = "construction.throwing-reaction-is-reported", Run = ConstructionCases.ThrowingReactionIsReported });
            list.Add(new Case { Name = "construction.trained-on-building", Run = ConstructionCases.TrainedOnBuilding });
            list.Add(new Case { Name = "construction.trained-by-unheld-building", Run = ConstructionCases.TrainedByUnheldBuilding });
            list.Add(new Case { Name = "upgrade.reaction-order", Run = UpgradeCases.ReactionOrder });
            list.Add(new Case { Name = "upgrade.same-object", Run = UpgradeCases.SameObjectThroughUpgrade });
            list.Add(new Case { Name = "upgrade.plain-building-taken-in", Run = UpgradeCases.PlainBuildingTakenIn });
            list.Add(new Case { Name = "upgrade.cancel-keeps-type", Run = UpgradeCases.CancelKeepsType });
            list.Add(new Case { Name = "upgrade.death-mid-upgrade", Run = UpgradeCases.DeathMidUpgrade });
            list.Add(new Case { Name = "upgrade.throwing-reaction-is-reported", Run = UpgradeCases.ThrowingReactionIsReported });
            list.Add(new Case { Name = "typechange.morph-runs-once", Run = TypeChangeCases.MorphRunsOnce });
            list.Add(new Case { Name = "typechange.sweep-catches-quiet-morph", Run = TypeChangeCases.SweepCatchesQuietMorph });
            list.Add(new Case { Name = "typechange.spell-event-is-immediate", Run = TypeChangeCases.SpellEventIsImmediate });
            list.Add(new Case { Name = "typechange.upgrade-finish-runs-both", Run = TypeChangeCases.UpgradeFinishRunsBoth });
            list.Add(new Case { Name = "typechange.nothing-when-type-stays", Run = TypeChangeCases.NothingWhenTypeStays });
            list.Add(new Case { Name = "typechange.removed-unit-runs-nothing", Run = TypeChangeCases.RemovedUnitRunsNothing });
            list.Add(new Case { Name = "typechange.nothing-registered-without-hook", Run = TypeChangeCases.NothingRegisteredWithoutHook });
            list.Add(new Case { Name = "delivery.reaction-order", Run = DeliveryCases.ReactionOrder });
            list.Add(new Case { Name = "delivery.untaken-is-let-go", Run = DeliveryCases.UntakenIsLetGo });
            list.Add(new Case { Name = "delivery.nearest-building-and-own-player", Run = DeliveryCases.NearestBuildingAndOwnPlayer });
            list.Add(new Case { Name = "delivery.right-click-on-own-building", Run = DeliveryCases.RightClickOnOwnBuilding });
            list.Add(new Case { Name = "spending.falls-count", Run = SpendingCases.FallsCount });
            list.Add(new Case { Name = "spending.code-is-not-spending", Run = SpendingCases.CodeIsNotSpending });
            list.Add(new Case { Name = "spending.refund-after-the-event", Run = SpendingCases.RefundAfterTheEvent });
            list.Add(new Case { Name = "spending.refund-after-the-event-forgets-the-build", Run = SpendingCases.RefundAfterTheEventForgetsTheBuild });
            list.Add(new Case { Name = "spending.refund-after-the-event-leaves-the-other", Run = SpendingCases.RefundAfterTheEventLeavesTheOther });
            list.Add(new Case { Name = "spending.refund-after-the-event-keeps-the-other-matched", Run = SpendingCases.RefundAfterTheEventKeepsTheOtherMatched });
            list.Add(new Case { Name = "spending.training-refund-keeps-the-build", Run = SpendingCases.TrainingRefundKeepsTheBuild });
            list.Add(new Case { Name = "spending.building-refund-keeps-the-build", Run = SpendingCases.BuildingRefundKeepsTheBuild });
            list.Add(new Case { Name = "spending.training-refund-then-build-refund", Run = SpendingCases.TrainingRefundThenBuildRefund });
            list.Add(new Case { Name = "spending.token-hero-cancel-leaves-the-builds-refund", Run = SpendingCases.TokenHeroCancelLeavesTheBuildsRefund });
            list.Add(new Case { Name = "spending.token-hero-cancel-leaves-the-builds-refund-token-last", Run = SpendingCases.TokenHeroCancelLeavesTheBuildsRefundTokenLast });
            list.Add(new Case { Name = "spending.paid-hero-cancel-claims-its-refund", Run = SpendingCases.PaidHeroCancelClaimsItsRefund });
            list.Add(new Case { Name = "spending.two-builds-of-one-cost", Run = SpendingCases.TwoBuildsOfOneCost });
            list.Add(new Case { Name = "spending.builders-event-names-the-refunded-build", Run = SpendingCases.BuildersEventNamesTheRefundedBuild });
            list.Add(new Case { Name = "spending.older-build-starts-after-the-newers-refund", Run = SpendingCases.OlderBuildStartsAfterNewersRefund });
            list.Add(new Case { Name = "spending.older-builders-own-event-changes-nothing", Run = SpendingCases.OlderBuildersOwnEventChangesNothing });
            list.Add(new Case { Name = "spending.only-the-first-event-counts", Run = SpendingCases.OnlyTheFirstEventCounts });
            list.Add(new Case { Name = "spending.another-units-event-changes-nothing", Run = SpendingCases.AnotherUnitsEventChangesNothing });
            list.Add(new Case { Name = "spending.removed-builder-keeps-the-oldest-taken", Run = SpendingCases.RemovedBuilderKeepsTheOldestTaken });
            list.Add(new Case { Name = "spending.dying-buildings-queue-keeps-the-build", Run = SpendingCases.DyingBuildingsQueueKeepsTheBuild });
            list.Add(new Case { Name = "spending.dying-buildings-queue-keeps-the-build-with-lumber", Run = SpendingCases.DyingBuildingsQueueKeepsTheBuildWithLumber });
            list.Add(new Case { Name = "spending.refund-before-the-event", Run = SpendingCases.RefundBeforeTheEvent });
            list.Add(new Case { Name = "spending.unsummon-is-income", Run = SpendingCases.UnsummonIsIncome });
            list.Add(new Case { Name = "spending.unstarted-build-is-refunded", Run = SpendingCases.UnstartedBuildIsRefunded });
            list.Add(new Case { Name = "spending.another-build-keeps-only-its-cost", Run = SpendingCases.AnotherBuildKeepsOnlyItsCost });
            list.Add(new Case { Name = "spending.started-build-is-spent", Run = SpendingCases.StartedBuildIsSpent });
            list.Add(new Case { Name = "spending.only-what-was-paid-waits", Run = SpendingCases.OnlyWhatWasPaidWaits });
            list.Add(new Case { Name = "spending.income-before-a-refund", Run = SpendingCases.IncomeBeforeARefund });
            list.Add(new Case { Name = "spending.same-cost-two-builders", Run = SpendingCases.SameCostTwoBuilders });
            list.Add(new Case { Name = "spending.several-orders-in-a-row", Run = SpendingCases.SeveralOrdersInARow });
            list.Add(new Case { Name = "spending.gone-builder-is-forgotten", Run = SpendingCases.GoneBuilderIsForgotten });
            list.Add(new Case { Name = "spending.income-is-no-refund", Run = SpendingCases.IncomeIsNoRefund });
            list.Add(new Case { Name = "spending.gathered-is-no-refund", Run = SpendingCases.GatheredIsNoRefund });
            list.Add(new Case { Name = "spending.unwatched-read-throws", Run = SpendingCases.UnwatchedReadThrows });
        }

        /// <summary>The cases of a unit's hidden, pathing, invulnerable, flying, defense and timed life states.</summary>
        private static void AddUnitStates(List<Case> list)
        {
            list.Add(new Case { Name = "unit-states.hidden", Run = UnitStateCases.Hidden });
            list.Add(new Case { Name = "unit-states.collision", Run = UnitStateCases.Collision });
            list.Add(new Case { Name = "unit-states.invulnerable", Run = UnitStateCases.Invulnerable });
            list.Add(new Case { Name = "unit-states.flying-and-ground", Run = UnitStateCases.FlyingAndGround });
            list.Add(new Case { Name = "unit-states.defense-type", Run = UnitStateCases.Defense });
            list.Add(new Case { Name = "unit-states.expire", Run = UnitStateCases.Expire });
            list.Add(new Case { Name = "unit-states.expire-earlier-end", Run = UnitStateCases.ExpireEarlierEnd });
            list.Add(new Case { Name = "unit-states.add-ability-permanent", Run = UnitStateCases.AddAbilityPermanent });
            list.Add(new Case { Name = "unit-states.gone-unit", Run = UnitStateCases.GoneUnit });
        }

        /// <summary>The summons' cases (decision 227).</summary>
        private static void AddSummons(List<Case> list)
        {
            list.Add(new Case { Name = "summons.made-and-linked", Run = SummonCases.MadeAndLinked });
            list.Add(new Case { Name = "summons.no-time-no-timed-life", Run = SummonCases.NoTimeNoTimedLife });
            list.Add(new Case { Name = "summons.scope-end-kills", Run = SummonCases.ScopeEndKills });
            list.Add(new Case { Name = "summons.removed-lets-go", Run = SummonCases.RemovedLetsGo });
            list.Add(new Case { Name = "summons.timed-life-kills", Run = SummonCases.TimedLifeKills });
            list.Add(new Case { Name = "summons.limit-kills-oldest", Run = SummonCases.LimitKillsOldest });
            list.Add(new Case { Name = "summons.limit-counts-morphed", Run = SummonCases.LimitCountsMorphed });
            list.Add(new Case { Name = "summons.dies-with-summoner", Run = SummonCases.DiesWithSummoner });
            list.Add(new Case { Name = "summons.reaction-order", Run = SummonCases.ReactionOrder });
            list.Add(new Case { Name = "summons.game-summon-links", Run = SummonCases.GameSummonLinks });
            list.Add(new Case { Name = "summons.game-summon-of-no-unit", Run = SummonCases.GameSummonOfNoUnit });
            list.Add(new Case { Name = "summons.ended-scope-dies-at-once", Run = SummonCases.EndedScopeDiesAtOnce });
            list.Add(new Case { Name = "pets.linked", Run = PetCases.Linked });
            list.Add(new Case { Name = "pets.let-go", Run = PetCases.LetGo });
            list.Add(new Case { Name = "pets.reactions", Run = PetCases.Reactions });
            list.Add(new Case { Name = "pets.refused", Run = PetCases.Refused });
            list.Add(new Case { Name = "events.attack", Run = EventReactionCases.Attack });
            list.Add(new Case { Name = "events.attack-unseen", Run = EventReactionCases.AttackUnseen });
            list.Add(new Case { Name = "events.item-used", Run = EventReactionCases.ItemUsed });
            list.Add(new Case { Name = "events.cast-starts", Run = EventReactionCases.CastStarts });
            list.Add(new Case { Name = "events.owner-changed", Run = EventReactionCases.OwnerChanged });
            list.Add(new Case { Name = "events.map-training", Run = EventReactionCases.MapTraining });
            list.Add(new Case { Name = "events.revive", Run = EventReactionCases.Revive });
            list.Add(new Case { Name = "events.cast-ends", Run = EventReactionCases.CastEnds });
            list.Add(new Case { Name = "events.reincarnation", Run = EventReactionCases.Reincarnation });
        }

        /// <summary>Adds the cases for giving and taking abilities and setting their level.</summary>
        private static void AddUnitAbilities(List<Case> list)
        {
            list.Add(new Case { Name = "abilities.add-gives-level-one", Run = UnitAbilityCases.AddGivesLevelOne });
            list.Add(new Case { Name = "abilities.level-of-missing-reported", Run = UnitAbilityCases.LevelOfMissingReported });
            list.Add(new Case { Name = "abilities.add-has-remove-generic", Run = UnitAbilityCases.Generic });
            list.Add(new Case { Name = "abilities.add-when-had-keeps-level", Run = UnitAbilityCases.AddWhenHadKeepsLevel });
            list.Add(new Case { Name = "abilities.add-kept-through-morph", Run = UnitAbilityCases.AddKeptThroughMorph });
            list.Add(new Case { Name = "abilities.remove-takes-it", Run = UnitAbilityCases.RemoveTakesIt });
            list.Add(new Case { Name = "abilities.gone", Run = UnitAbilityCases.Gone });
            list.Add(new Case { Name = "abilities.level-set", Run = UnitAbilityCases.LevelSet });
            list.Add(new Case { Name = "abilities.level-kept-in-range", Run = UnitAbilityCases.LevelKeptInRange });
            list.Add(new Case { Name = "abilities.hero-add-runs-learn", Run = UnitAbilityCases.HeroAddRunsLearn });
            list.Add(new Case { Name = "abilities.hero-level-runs-learn-per-level", Run = UnitAbilityCases.HeroLevelRunsLearnPerLevel });
            list.Add(new Case { Name = "abilities.hero-level-past-last-stops-at-last", Run = UnitAbilityCases.HeroLevelPastLastStopsAtLast });
            list.Add(new Case { Name = "abilities.hero-level-lowered-runs-nothing", Run = UnitAbilityCases.HeroLevelLoweredRunsNothing });
            list.Add(new Case { Name = "abilities.hero-reaction-lowering-ends-steps", Run = UnitAbilityCases.HeroReactionLoweringEndsSteps });
            list.Add(new Case { Name = "abilities.only-hero-skills-of-heroes-learn", Run = UnitAbilityCases.OnlyHeroSkillsOfHeroesLearn });
            list.Add(new Case { Name = "abilities.remove-runs-on-lost", Run = UnitAbilityCases.RemoveRunsOnLost });
            list.Add(new Case { Name = "abilities.only-hero-skills-of-heroes-are-lost", Run = UnitAbilityCases.OnlyHeroSkillsOfHeroesAreLost });
            list.Add(new Case { Name = "abilities.remove-ends-running-cast", Run = UnitAbilityCases.RemoveEndsRunningCast });
            list.Add(new Case { Name = "abilities.lost-listens-for-nothing", Run = UnitAbilityCases.LostListensForNothing });
        }

        /// <summary>Adds the hero cases.</summary>
        private static void AddHeroes(List<Case> list)
        {
            list.Add(new Case { Name = "heroes.unregistered-is-hero", Run = HeroCases.UnregisteredIsHero });
            list.Add(new Case { Name = "heroes.experience", Run = HeroCases.Experience });
            list.Add(new Case { Name = "heroes.level", Run = HeroCases.Level });
            list.Add(new Case { Name = "heroes.level-up", Run = HeroCases.LevelUp });
            list.Add(new Case { Name = "heroes.add-experience", Run = HeroCases.AddExperience });
            list.Add(new Case { Name = "heroes.experience-to-next-level", Run = HeroCases.ExperienceToNextLevel });
            list.Add(new Case { Name = "heroes.installed-experience", Run = HeroCases.InstalledExperience });
            list.Add(new Case { Name = "heroes.experience-gone", Run = HeroCases.ExperienceGone });
            list.Add(new Case { Name = "heroes.experience-without-handle", Run = HeroCases.ExperienceWithoutHandle });
            list.Add(new Case { Name = "heroes.kill-experience-by-hero-level", Run = HeroCases.KillExperienceByHeroLevel });
            list.Add(new Case { Name = "heroes.kill-experience-is-split-among-heroes-in-range", Run = HeroCases.KillExperienceIsSplitAmongHeroesInRange });
            list.Add(new Case { Name = "heroes.kill-experience-follows-installed-constants", Run = HeroCases.KillExperienceFollowsInstalledConstants });
            list.Add(new Case { Name = "heroes.experience-gives-levels", Run = HeroCases.ExperienceGivesLevels });
            list.Add(new Case { Name = "heroes.level-gives-experience", Run = HeroCases.LevelGivesExperience });
            list.Add(new Case { Name = "heroes.installed-experience-gives-levels", Run = HeroCases.InstalledExperienceGivesLevels });
            list.Add(new Case { Name = "heroes.stats", Run = HeroCases.Stats });
            list.Add(new Case { Name = "heroes.stat-bonus", Run = HeroCases.StatBonus });
            list.Add(new Case { Name = "heroes.stat-bonus-without-handle", Run = HeroCases.StatBonusWithoutHandle });
            list.Add(new Case { Name = "heroes.skill-points", Run = HeroCases.SkillPoints });
            list.Add(new Case { Name = "heroes.skill-points-from-levels", Run = HeroCases.SkillPointsFromLevels });
            list.Add(new Case { Name = "heroes.revive", Run = HeroCases.Revive });
            list.Add(new Case { Name = "heroes.gone", Run = HeroCases.Gone });
            list.Add(new Case { Name = "heroes.gone-before-sweep", Run = HeroCases.GoneBeforeSweep });
            list.Add(new Case { Name = "heroes.proper-name", Run = HeroCases.ProperName });
            list.Add(new Case { Name = "heroes.shared-without-handle", Run = HeroCases.SharedWithoutHandle });
            list.Add(new Case { Name = "heroes.level-up-order", Run = HeroReactionCases.LevelUpOrder });
            list.Add(new Case { Name = "heroes.level-jump", Run = HeroReactionCases.LevelJump });
            list.Add(new Case { Name = "heroes.lowered-in-jump", Run = HeroReactionCases.LoweredInJump });
            list.Add(new Case { Name = "heroes.level-up-from-experience", Run = HeroReactionCases.LevelUpFromExperience });
            list.Add(new Case { Name = "heroes.level-up-through-set-level", Run = HeroReactionCases.LevelUpThroughSetLevel });
            list.Add(new Case { Name = "heroes.level-up-from-taken-in", Run = HeroReactionCases.LevelUpFromTakenIn });
            list.Add(new Case { Name = "heroes.level-up-after-quiet-levels", Run = HeroReactionCases.LevelUpAfterQuietLevels });
            list.Add(new Case { Name = "heroes.level-up-raised-in-reaction", Run = HeroReactionCases.LevelUpRaisedInReaction });
            list.Add(new Case { Name = "heroes.level-up-first-seen", Run = HeroReactionCases.LevelUpFirstSeen });
            list.Add(new Case { Name = "heroes.level-up-takes-in-entering-heroes", Run = HeroReactionCases.LevelUpTakesInEnteringHeroes });
            list.Add(new Case { Name = "heroes.level-up-stops-when-removed", Run = HeroReactionCases.LevelUpStopsWhenRemoved });
            list.Add(new Case { Name = "heroes.level-up-listens", Run = HeroReactionCases.LevelUpListens });
            list.Add(new Case { Name = "heroes.skill-listens", Run = HeroReactionCases.SkillListens });
            list.Add(new Case { Name = "heroes.skill-order", Run = HeroReactionCases.SkillOrder });
            list.Add(new Case { Name = "heroes.skill-raised", Run = HeroReactionCases.SkillRaised });
            list.Add(new Case { Name = "heroes.ability-learned-listens", Run = HeroReactionCases.AbilityLearnedListens });
            list.Add(new Case { Name = "heroes.skill-without-point", Run = HeroReactionCases.SkillWithoutPoint });
        }

        /// <summary>Adds the damage package's cases for a miss, the marks on a hit, area and power, and heals (AddLast is full: Lua allows 200 locals in a function).</summary>
        private static void AddHitsAndHeals(List<Case> list)
        {
            list.Add(new Case { Name = "damage.deal-area-and-power", Run = DamageCases.DealAreaAndPower });
            list.Add(new Case { Name = "damage-package.miss-takes-nothing", Run = HitMarkCases.MissTakesNothing });
            list.Add(new Case { Name = "damage-package.miss-readable-later", Run = HitMarkCases.MissReadableLater });
            list.Add(new Case { Name = "damage-package.miss-after-armor-reported", Run = HitMarkCases.MissAfterArmorReported });
            list.Add(new Case { Name = "damage-package.miss-text", Run = HitMarkCases.MissText });
            list.Add(new Case { Name = "damage-package.miss-text-over-the-source", Run = HitMarkCases.MissTextOverTheSource });
            list.Add(new Case { Name = "damage-package.marks", Run = HitMarkCases.Marks });
            list.Add(new Case { Name = "damage-package.area-and-power", Run = HitMarkCases.AreaAndPower });
            list.Add(new Case { Name = "damage-package.heal-adds-life", Run = HealCases.HealAddsLife });
            list.Add(new Case { Name = "damage-package.heal-order", Run = HealCases.HealOrder });
            list.Add(new Case { Name = "damage-package.heal-done-and-over", Run = HealCases.HealDoneAndOver });
            list.Add(new Case { Name = "damage-package.heal-changed-amount", Run = HealCases.HealChangedAmount });
            list.Add(new Case { Name = "damage-package.heal-crit", Run = HealCases.HealCrit });
            list.Add(new Case { Name = "damage-package.heal-refused", Run = HealCases.HealRefused });
            list.Add(new Case { Name = "damage-package.heal-chain-shared-with-hits", Run = HealCases.HealChainSharedWithHits });
            list.Add(new Case { Name = "damage-package.heal-is-no-hit", Run = HealCases.HealIsNoHit });
        }

        /// <summary>Adds the stats package's cases: each ready-made stat's effect on hits and heals, barriers, stagger, abilities, cast speed and kills' gains, and fights in the simulation (its own method: the others are near Lua's 200 locals).</summary>
        private static void AddStatsPackage(List<Case> list)
        {
            list.Add(new Case { Name = "stats-package.no-stats-no-effect", Run = StatEffectCases.NoStatsNoEffect });
            list.Add(new Case { Name = "stats-package.reading-matches-get", Run = StatEffectCases.ReadingMatchesGet });
            list.Add(new Case { Name = "stats-package.miss-and-hit-chance", Run = StatEffectCases.MissAndHitChance });
            list.Add(new Case { Name = "stats-package.miss-rate", Run = StatEffectCases.MissRate });
            list.Add(new Case { Name = "stats-package.parry", Run = StatEffectCases.Parry });
            list.Add(new Case { Name = "stats-package.missed-hit-gets-nothing", Run = StatEffectCases.MissedHitGetsNothing });
            list.Add(new Case { Name = "stats-package.power", Run = StatEffectCases.Power });
            list.Add(new Case { Name = "stats-package.crit", Run = StatEffectCases.Crit });
            list.Add(new Case { Name = "stats-package.crit-rate", Run = StatEffectCases.CritRate });
            list.Add(new Case { Name = "stats-package.armor-penetration", Run = StatEffectCases.ArmorPenetration });
            list.Add(new Case { Name = "stats-package.resistance", Run = StatEffectCases.Resistance });
            list.Add(new Case { Name = "stats-package.area-reduction", Run = StatEffectCases.AreaReduction });
            list.Add(new Case { Name = "stats-package.block", Run = StatEffectCases.Block });
            list.Add(new Case { Name = "stats-package.barrier-absorbs", Run = StatEffectCases.BarrierAbsorbs });
            list.Add(new Case { Name = "stats-package.barrier-ends", Run = StatEffectCases.BarrierEnds });
            list.Add(new Case { Name = "stats-package.barrier-order", Run = StatEffectCases.BarrierOrder });
            list.Add(new Case { Name = "stats-package.marks-add", Run = StatEffectCases.MarksAdd });
            list.Add(new Case { Name = "stats-package.own-shield-after-package", Run = StatEffectCases.OwnShieldAfterPackage });
            list.Add(new Case { Name = "stats-package.stagger", Run = StatEffectCases.Stagger });
            list.Add(new Case { Name = "stats-package.stagger-ticks", Run = StatEffectCases.StaggerTicks });
            list.Add(new Case { Name = "stats-package.stagger-tick-attack-type", Run = StatEffectCases.StaggerTickAttackType });
            list.Add(new Case { Name = "stats-package.order-after-armor", Run = StatEffectCases.OrderAfterArmor });
            list.Add(new Case { Name = "stats-package.order-before-armor", Run = StatEffectCases.OrderBeforeArmor });
            list.Add(new Case { Name = "stats-package.steal-and-leech", Run = StatEffectCases.StealAndLeech });
            list.Add(new Case { Name = "stats-package.healing-bonus-and-crit", Run = StatEffectCases.HealingBonusAndCrit });
            list.Add(new Case { Name = "stats-package.zero-hit-gets-nothing", Run = StatEffectCases.ZeroHitGetsNothing });
            list.Add(new Case { Name = "stats-package.texts-off", Run = StatEffectCases.TextsOff });
            list.Add(new Case { Name = "stats-package.texts-where", Run = StatEffectCases.TextsWhere });
            list.Add(new Case { Name = "stats-package.fight-evasion-halves-the-hits", Run = StatFightCases.EvasionHalvesTheHits });
            list.Add(new Case { Name = "stats-package.fight-crit-build-kills-sooner", Run = StatFightCases.CritBuildKillsSooner });
            list.Add(new Case { Name = "stats-package.fight-barrier-lengthens-the-fight", Run = StatFightCases.BarrierLengthensTheFight });
            list.Add(new Case { Name = "stats-package.ability-cooldown-reduction", Run = StatAbilityCases.CooldownReduction });
            list.Add(new Case { Name = "stats-package.ability-mana-cost-reduction", Run = StatAbilityCases.ManaCostReduction });
            list.Add(new Case { Name = "stats-package.ability-cast-range", Run = StatAbilityCases.CastRange });
            list.Add(new Case { Name = "stats-package.ability-new-abilities-and-levels", Run = StatAbilityCases.NewAbilitiesAndLevels });
            list.Add(new Case { Name = "stats-package.ability-unit-without-stats-untouched", Run = StatAbilityCases.UnitWithoutStatsUntouched });
            list.Add(new Case { Name = "stats-package.ability-cast-speed", Run = StatAbilityCases.CastSpeed });
            list.Add(new Case { Name = "stats-package.ability-skill-learned-later", Run = StatAbilityCases.SkillLearnedLater });
            list.Add(new Case { Name = "stats-package.ability-relearned-starts-from-data", Run = StatAbilityCases.RelearnedStartsFromData });
            list.Add(new Case { Name = "stats-package.ability-skill-relearned-starts-from-data", Run = StatAbilityCases.SkillRelearnedStartsFromData });
            list.Add(new Case { Name = "stats-package.gain-experience", Run = StatGainCases.ExperienceGain });
            list.Add(new Case { Name = "stats-package.gain-gold-bonus", Run = StatGainCases.GoldBonus });
            list.Add(new Case { Name = "stats-package.gain-unit-and-player-add", Run = StatGainCases.UnitAndPlayerAdd });
            list.Add(new Case { Name = "stats-package.gain-negative-percent", Run = StatGainCases.NegativePercent });
            list.Add(new Case { Name = "stats-package.gain-rounding-over-kills", Run = StatGainCases.RoundingOverKills });
            list.Add(new Case { Name = "stats-package.gain-spared-hit-leaves-nothing", Run = StatGainCases.SparedHitLeavesNothing });
            list.Add(new Case { Name = "stats-package.gain-maps-own-gift-comes-after", Run = StatGainCases.MapsOwnGiftComesAfter });
            list.Add(new Case { Name = "stats-package.gain-neither-stat-costs-nothing", Run = StatGainCases.NeitherStatCostsNothing });
            list.Add(new Case { Name = "stats-package.gain-typed-experience", Run = StatGainCases.TypedExperienceGain });
            list.Add(new Case { Name = "stats-package.gain-typed-gold-bonus", Run = StatGainCases.TypedGoldBonus });
            list.Add(new Case { Name = "stats-package.gain-no-type-base-costs-nothing", Run = StatGainCases.NoTypeBaseCostsNothing });
            list.Add(new Case { Name = "stats-package.ability-typed-bases", Run = StatAbilityCases.TypedBases });
        }

        /// <summary>Adds the cases for what an outside review found in the stats (its own method: the others are near Lua's 200 locals).</summary>
        private static void AddStatsReview(List<Case> list)
        {
            list.Add(new Case { Name = "stats.review-whole-rounds-exactly", Run = StatReviewCases.WholeRoundsExactly });
            list.Add(new Case { Name = "stats.review-reads-make-nothing", Run = StatReviewCases.ReadsMakeNothing });
            list.Add(new Case { Name = "stats.review-bare-reads-match-a-sheet", Run = StatReviewCases.BareReadsMatchASheet });
            list.Add(new Case { Name = "stats.review-read-first-or-not", Run = StatReviewCases.ReadFirstOrNot });
            list.Add(new Case { Name = "stats.review-capped-by-replaced", Run = StatReviewCases.CappedByReplaced });
            list.Add(new Case { Name = "stats.review-announced-from-the-last-total", Run = StatReviewCases.AnnouncedFromTheLastTotal });
            list.Add(new Case { Name = "stats.review-attributes-are-whole", Run = StatReviewCases.AttributesAreWhole });
            list.Add(new Case { Name = "stats.review-game-numbers-as-the-game-has-them", Run = StatReviewCases.GameNumbersAsTheGameHasThem });
            list.Add(new Case { Name = "stats-package.review-late-gift-is-not-multiplied", Run = StatGainCases.LateGiftIsNotMultiplied });
            list.Add(new Case { Name = "stats-package.review-player-formula-counts-at-a-kill", Run = StatGainCases.PlayerFormulaCountsAtAKill });
            list.Add(new Case { Name = "stats-package.review-reading-counts-formulas-and-caps", Run = StatEffectCases.ReadingCountsFormulasAndCaps });
            list.Add(new Case { Name = "stats-package.review-barrier-of-ended-holder", Run = StatEffectCases.BarrierOfEndedHolder });
            list.Add(new Case { Name = "stats-package.barrier-refills", Run = StatEffectCases.BarrierRefills });
            list.Add(new Case { Name = "stats-package.barrier-resizes", Run = StatEffectCases.BarrierResizes });
            list.Add(new Case { Name = "stats-package.review-parry-at-the-limit", Run = StatEffectCases.ParryAtTheLimit });
            list.Add(new Case { Name = "stats-package.review-formula-or-cap-from-the-start", Run = StatAbilityCases.FormulaOrCapFromTheStart });
            list.Add(new Case { Name = "stats-package.item-ability-scaled-on-pick-up", Run = StatAbilityCases.ItemAbilityScaledOnPickUp });
            list.Add(new Case { Name = "stats-package.item-ability-given-back-at-drop", Run = StatAbilityCases.ItemAbilityGivenBackAtDrop });
            list.Add(new Case { Name = "stats-package.item-ability-two-of-one-item", Run = StatAbilityCases.TwoOfOneItemEachScaled });
            list.Add(new Case { Name = "stats-package.item-ability-follows-stat-changes", Run = StatAbilityCases.ItemAbilityFollowsStatChanges });
            list.Add(new Case { Name = "stats-package.item-ability-held-before-the-stats", Run = StatAbilityCases.ItemHeldBeforeTheStats });
            list.Add(new Case { Name = "stats-package.item-ability-covers-the-units-own", Run = StatAbilityCases.ItemAbilityCoveringTheUnitsOwn });
            list.Add(new Case { Name = "stats-package.item-ability-worn-scaled-once", Run = StatAbilityCases.ItemAbilityWornScaledOnce });
            list.Add(new Case { Name = "stats-package.item-ability-asked-again-after-a-move", Run = StatAbilityCases.ItemAbilityAskedAgainAfterAMove });
            list.Add(new Case { Name = "stats-package.item-ability-taken-off-by-hand", Run = StatAbilityCases.ItemAbilityTakenOffByHand });
            list.Add(new Case { Name = "stats-package.item-ability-consumable-in-bag", Run = StatAbilityCases.ItemAbilityConsumableInBag });
            list.Add(new Case { Name = "stats-package.item-ability-removed-while-carried", Run = StatAbilityCases.ItemAbilityRemovedWhileCarried });
        }

        /// <summary>Adds the item, destructable, damage, ability and buff cases, and the rest (Lua allows 200 locals in a function, and each case made here is one).</summary>
        private static void AddHudChat(List<Case> list)
        {
            list.Add(new Case { Name = "hud.chat-messages-visible", Run = HudCases.ChatMessagesVisible });
        }

        /// <summary>The game's chat box: its typed text and Enter, from GameUi().ChatBox.</summary>
        private static void AddChatBox(List<Case> list)
        {
            list.Add(new Case { Name = "chat-box.found-and-listened", Run = ChatBoxCases.FoundAndListened });
            list.Add(new Case { Name = "chat-box.typing", Run = ChatBoxCases.Typing });
            list.Add(new Case { Name = "chat-box.submitting", Run = ChatBoxCases.Submitting });
            list.Add(new Case { Name = "chat-box.empty-and-esc", Run = ChatBoxCases.EmptyAndEsc });
            list.Add(new Case { Name = "chat-box.enter-once", Run = ChatBoxCases.EnterOnce });
            list.Add(new Case { Name = "chat-box.handlers", Run = ChatBoxCases.Handlers });
            list.Add(new Case { Name = "chat-box.survives-a-load", Run = ChatBoxCases.SurvivesALoad });
            list.Add(new Case { Name = "chat-box.not-found", Run = ChatBoxCases.NotFound });
            list.Add(new Case { Name = "chat-box.in-a-simulation", Run = ChatBoxCases.InASimulation });
        }

        private static void AddLast(List<Case> list)
        {
            list.Add(new Case { Name = "items.registered-class", Run = ItemCases.RegisteredClass });
            list.Add(new Case { Name = "items.in-range-and-rect", Run = ItemCases.InRangeAndRect });
            list.Add(new Case { Name = "items.name", Run = ItemCases.ItemName });
            list.Add(new Case { Name = "items.tooltips", Run = ItemCases.ItemTooltips });
            list.Add(new Case { Name = "items.fallback-class", Run = ItemCases.FallbackClass });
            list.Add(new Case { Name = "items.pickup-order", Run = ItemCases.PickupOrder });
            list.Add(new Case { Name = "items.drop-order", Run = ItemCases.DropOrder });
            list.Add(new Case { Name = "items.listen", Run = ItemCases.Listens });
            list.Add(new Case { Name = "items.sweep", Run = ItemCases.SweepDetectsRemoval });
            list.Add(new Case { Name = "items.owned-create", Run = ItemCases.OwnedByOwner });
            list.Add(new Case { Name = "items.create-of-class", Run = ItemCases.CreateOfClass });
            list.Add(new Case { Name = "shadowed-fields.owner", Run = ShadowFieldCases.Scope });
            list.Add(new Case { Name = "shadowed-fields.hero", Run = ShadowFieldCases.Hero });
            list.Add(new Case { Name = "shadowed-fields.item", Run = ShadowFieldCases.Item });
            list.Add(new Case { Name = "damage.deal-from-code", Run = DamageCases.DealFromCode });
            list.Add(new Case { Name = "damage.deal-runs-reactions", Run = DamageCases.DealRunsReactions });
            list.Add(new Case { Name = "damage.deal-refused", Run = DamageCases.DealRefused });
            list.Add(new Case { Name = "damage.deal-to-the-dead", Run = DamageCases.DealToTheDead });
            list.Add(new Case { Name = "damage.deal-is-attack", Run = DamageCases.DealIsAttack });
            list.Add(new Case { Name = "damage.destructable", Run = DamageCases.DealToDestructable });
            list.Add(new Case { Name = "damage.destructable-gone", Run = DamageCases.DealToDestructableGone });
            list.Add(new Case { Name = "damage.destructable-takes-life", Run = DamageCases.DestructableTakesLife });
            list.Add(new Case { Name = "damage.destructable-dies", Run = DamageCases.DestructableDies });
            list.Add(new Case { Name = "damage.destructable-invulnerable", Run = DamageCases.DestructableInvulnerableTakesNone });
            list.Add(new Case { Name = "items.charges", Run = ItemCases.Charges });
            list.Add(new Case { Name = "items.last-use-of-a-perishable-item", Run = ItemCases.LastUseOfAPerishableItem });
            list.Add(new Case { Name = "items.player", Run = ItemCases.PlayerOf });
            list.Add(new Case { Name = "items.owner-follows-the-pick-up", Run = ItemCases.OwnerFollowsThePickUp });
            list.Add(new Case { Name = "items.owner-follows-an-unseen-pick-up", Run = ItemCases.OwnerFollowsAnUnseenPickUp });
            list.Add(new Case { Name = "items.owner-follows-a-new-carrier", Run = ItemCases.OwnerFollowsANewCarrier });
            list.Add(new Case { Name = "items.position", Run = ItemCases.Position });
            list.Add(new Case { Name = "items.place-keeps-the-place-the-game-gives", Run = ItemCases.PlaceAtKeepsThePlaceTheGameGives });
            list.Add(new Case { Name = "items.place-removed-keeps-the-last-place", Run = ItemCases.PlaceAtOnARemovedItemKeepsTheLastPlace });
            list.Add(new Case { Name = "items.carrier", Run = ItemCases.Carrier });
            list.Add(new Case { Name = "items.carrier-in-hooks", Run = ItemCases.CarrierInHooks });
            list.Add(new Case { Name = "items.carrier-dies", Run = ItemCases.CarrierDies });
            list.Add(new Case { Name = "items.carrier-unseen", Run = ItemCases.CarrierUnseen });
            list.Add(new Case { Name = "items.carrier-slot-move", Run = ItemCases.CarrierSlotMove });
            list.Add(new Case { Name = "items.carrier-hero-dies", Run = ItemCases.CarrierHeroDies });
            list.Add(new Case { Name = "items.dying-unit-drops-before-its-death", Run = ItemCases.DyingUnitDropsBeforeItsDeath });
            list.Add(new Case { Name = "items.dying-unit-drops-last-slot-first", Run = ItemCases.DyingUnitDropsLastSlotFirst });
            list.Add(new Case { Name = "items.dying-units-item-reads-its-place-when-dropped", Run = ItemCases.DyingUnitsItemReadsItsPlaceWhenDropped });
            list.Add(new Case { Name = "items.place-follows-the-carrier", Run = ItemCases.PlaceFollowsTheCarrier });
            list.Add(new Case { Name = "items.place-in-the-bag-follows-the-holder", Run = ItemCases.PlaceInTheBagFollowsTheHolder });
            list.Add(new Case { Name = "items.place-of-an-unseen-pick-up", Run = ItemCases.PlaceOfAnUnseenPickUpIsTheGames });
            list.Add(new Case { Name = "items.removed-unit-drops-after", Run = ItemCases.RemovedUnitDropsAfterTheCall });
            list.Add(new Case { Name = "items.give-into-a-slot", Run = ItemCases.GiveIntoASlot });
            list.Add(new Case { Name = "items.give-into-a-taken-slot-swaps", Run = ItemCases.GiveIntoATakenSlotSwaps });
            list.Add(new Case { Name = "items.give-a-held-item-into-a-slot", Run = ItemCases.GiveAHeldItemIntoASlot });
            list.Add(new Case { Name = "items.give-into-a-slot-refused", Run = ItemCases.GiveIntoASlotRefused });
            list.Add(new Case { Name = "items.create-for-a-unit", Run = ItemCases.CreateForAUnit });
            list.Add(new Case { Name = "items.create-for-a-full-unit", Run = ItemCases.CreateForAFullUnit });
            list.Add(new Case { Name = "items.create-into-a-slot", Run = ItemCases.CreateIntoASlot });
            list.Add(new Case { Name = "items.give-full-inventory", Run = ItemCases.GiveFullInventory });
            list.Add(new Case { Name = "items.give-held-again", Run = ItemCases.GiveHeldItemAgain });
            list.Add(new Case { Name = "items.freed-slot-first", Run = ItemCases.FreedSlotFirst });
            list.Add(new Case { Name = "items.player-gone-before-read", Run = ItemCases.PlayerGoneBeforeRead });
        }

        private static void AddLast2(List<Case> list)
        {
            list.Add(new Case { Name = "items.gone-reads-last", Run = ItemCases.ItemGoneReadsLast });
            list.Add(new Case { Name = "items.gone-before-sweep", Run = ItemCases.GoneBeforeSweep });
            list.Add(new Case { Name = "items.shared-without-handle", Run = ItemCases.SharedWithoutHandle });
            list.Add(new Case { Name = "destructable.position", Run = DestructableCases.Position });
            list.Add(new Case { Name = "destructables.watch", Run = DestructableCases.Watch });
            list.Add(new Case { Name = "destructables.sweep", Run = DestructableCases.SweepDetectsRemoval });
            list.Add(new Case { Name = "destructables.sweep-capped", Run = DestructableCases.SweepCapped });
            list.Add(new Case { Name = "destructables.sweep-takes-turns", Run = DestructableCases.SweepTakesTurns });
            list.Add(new Case { Name = "destructables.sweep-at-the-cap", Run = DestructableCases.SweepAtTheCap });
            list.Add(new Case { Name = "destructables.sweep-ends-neighbours", Run = DestructableCases.SweepEndsNeighbours });
            list.Add(new Case { Name = "destructables.sweep-while-the-list-empties", Run = DestructableCases.SweepWhileTheListEmpties });
            list.Add(new Case { Name = "destructables.remove-after-death", Run = DestructableCases.RemoveAfterDeath });
            list.Add(new Case { Name = "destructables.remove-living", Run = DestructableCases.RemoveLiving });
            list.Add(new Case { Name = "destructables.create-in-scope", Run = DestructableCases.CreateInScope });
            list.Add(new Case { Name = "destructables.replace", Run = DestructableCases.Replace });
            list.Add(new Case { Name = "destructables.create-class", Run = DestructableCases.CreateClass });
            list.Add(new Case { Name = "destructables.create-unmakeable", Run = DestructableCases.CreateUnmakeable });
            list.Add(new Case { Name = "destructables.create-in-ended-scope", Run = DestructableCases.CreateInEndedScope });
            list.Add(new Case { Name = "destructables.kill-runs-death", Run = DestructableCases.KillRunsDeath });
            list.Add(new Case { Name = "destructables.kill-dead-or-gone", Run = DestructableCases.KillDeadOrGone });
            list.Add(new Case { Name = "destructables.life-sets", Run = DestructableCases.LifeSets });
            list.Add(new Case { Name = "destructables.life-low-kills", Run = DestructableCases.LifeLowKills });
            list.Add(new Case { Name = "destructables.life-on-dead", Run = DestructableCases.LifeOnDead });
            list.Add(new Case { Name = "destructables.life-gone", Run = DestructableCases.LifeGone });
            list.Add(new Case { Name = "destructables.max-life-sets", Run = DestructableCases.MaxLifeSets });
            list.Add(new Case { Name = "destructables.max-life-without-handle", Run = DestructableCases.MaxLifeWithoutHandle });
            list.Add(new Case { Name = "destructables.restore-runs-restored", Run = DestructableCases.RestoreRunsRestored });
            list.Add(new Case { Name = "destructables.restore-then-kill", Run = DestructableCases.RestoreThenKill });
            list.Add(new Case { Name = "destructables.restore-living", Run = DestructableCases.RestoreLiving });
            list.Add(new Case { Name = "destructables.restored-reports-errors", Run = DestructableCases.RestoredReportsErrors });
            list.Add(new Case { Name = "components.ended-in-onremoved", Run = EndedCases.ReadInOnRemoved });
            list.Add(new Case { Name = "damage.order", Run = DamageCases.Order });
            list.Add(new Case { Name = "damage.change-amount", Run = DamageCases.ChangeAmount });
            list.Add(new Case { Name = "damage.unknown-units", Run = DamageCases.UnknownUnits });
            list.Add(new Case { Name = "damage.listen", Run = DamageCases.Listen });
            list.Add(new Case { Name = "damage.nested", Run = DamageCases.Nested });
            list.Add(new Case { Name = "damage.actor-ends-mid-dispatch", Run = DamageCases.ActorEndsMidDispatch });
            list.Add(new Case { Name = "damage.error-isolated", Run = DamageCases.ErrorIsolated });
            list.Add(new Case { Name = "damage.same-player", Run = DamageCases.SamePlayer });
            list.Add(new Case { Name = "damage.deal-tag-in-reactions", Run = DamageCases.DealTagInReactions });
            list.Add(new Case { Name = "damage-package.no-trigger-without-need", Run = InstallCases.NoTriggerWithoutNeed });
            list.Add(new Case { Name = "damage-package.listens-for-an-interface", Run = InstallCases.ListensForAnInterface });
            list.Add(new Case { Name = "damage-package.listens-for-on-damaged", Run = InstallCases.ListensForOnDamaged });
            list.Add(new Case { Name = "damage-package.order", Run = StageCases.Order });
            list.Add(new Case { Name = "damage-package.before-armor-changes", Run = StageCases.BeforeArmorChanges });
            list.Add(new Case { Name = "damage-package.armor-for-one-hit", Run = StageCases.ArmorForOneHit });
            list.Add(new Case { Name = "damage-package.after-armor-changes", Run = StageCases.AfterArmorChanges });
            list.Add(new Case { Name = "damage-package.type-set-after-armor-reported", Run = StageCases.TypeSetAfterArmorReported });
            list.Add(new Case { Name = "damage-package.removed-mid-stage", Run = StageCases.RemovedMidStage });
            list.Add(new Case { Name = "damage-package.melee-or-ranged", Run = StageCases.MeleeOrRanged });
            list.Add(new Case { Name = "damage-package.attack-type-change", Run = StageCases.AttackTypeChange });
        }

        private static void AddLast3(List<Case> list)
        {
            list.Add(new Case { Name = "damage-package.defense-type-for-one-hit", Run = StageCases.DefenseTypeForOneHit });
            list.Add(new Case { Name = "damage-package.attack-type-reads-late", Run = StageCases.AttackTypeReadsLate });
            list.Add(new Case { Name = "damage-package.lethal-spare", Run = LandingCases.LethalSpare });
            list.Add(new Case { Name = "damage-package.lethal-only-when-lethal", Run = LandingCases.LethalOnlyWhenLethal });
            list.Add(new Case { Name = "damage-package.landed-after-zero", Run = LandingCases.LandedAfterZero });
            list.Add(new Case { Name = "damage-package.burst-counts", Run = LandingCases.BurstCounts });
            list.Add(new Case { Name = "damage-package.immunity-stops", Run = LandingCases.ImmunityStops });
            list.Add(new Case { Name = "damage-package.immunity-after-type-change", Run = LandingCases.ImmunityAfterTypeChange });
            list.Add(new Case { Name = "damage-package.immunity-inside-hit", Run = LandingCases.ImmunityInsideHit });
            list.Add(new Case { Name = "damage-package.nested-keeps-outer", Run = LandingCases.NestedKeepsOuter });
            list.Add(new Case { Name = "damage-package.stray-open-ended", Run = LandingCases.StrayOpenEnded });
            list.Add(new Case { Name = "damage-package.lethal-after-bonus", Run = LandingCases.LethalAfterBonus });
            list.Add(new Case { Name = "damage-package.killed-only-killing-hit", Run = LandingCases.KilledOnlyKillingHit });
            list.Add(new Case { Name = "damage-package.bonus-kill-credits-the-bonus", Run = LandingCases.BonusKillCreditsTheBonus });
            list.Add(new Case { Name = "damage-package.lethal-stops-when-spared", Run = LandingCases.LethalStopsWhenSpared });
            list.Add(new Case { Name = "damage-package.removed-target-not-killed", Run = LandingCases.RemovedTargetNotKilled });
            list.Add(new Case { Name = "damage-package.outer-found-below-stray", Run = LandingCases.OuterFoundBelowStray });
            list.Add(new Case { Name = "damage-package.spare-after-lethal-deal", Run = LandingCases.SpareAfterLethalDeal });
            list.Add(new Case { Name = "damage-package.spare-after-own-lethal-deal", Run = LandingCases.SpareAfterOwnLethalDeal });
            list.Add(new Case { Name = "damage-package.lowered-still-lethal-after-deal", Run = LandingCases.LoweredStillLethalAfterDeal });
            list.Add(new Case { Name = "damage-package.type-out-of-range-refused", Run = StageCases.TypeOutOfRangeRefused });
            list.Add(new Case { Name = "damage-package.deal-stopped-returns-null", Run = DealCases.DealStoppedReturnsNull });
            list.Add(new Case { Name = "damage-package.raw-deal-chain-cut", Run = DealCases.RawDealChainCut });
            list.Add(new Case { Name = "damage-package.code-deal-of-zero-runs", Run = DealCases.CodeDealOfZeroRuns });
            list.Add(new Case { Name = "damage-package.zero-hit-quiet", Run = StageCases.ZeroHitQuiet });
            list.Add(new Case { Name = "damage-package.sourceless-hit-runs", Run = StageCases.SourcelessHitRuns });
            list.Add(new Case { Name = "damage-package.late-reaction-runs", Run = StageCases.LateReactionRuns });
            list.Add(new Case { Name = "damage-package.zero-attack-runs", Run = StageCases.ZeroAttackRuns });
            list.Add(new Case { Name = "damage-package.lethal-reaction-kill-credits-its-hit", Run = LandingCases.LethalReactionKillCreditsItsHit });
            list.Add(new Case { Name = "damage-package.deal-returns-hit", Run = DealCases.DealReturnsHit });
            list.Add(new Case { Name = "damage-package.deal-attack-type", Run = DealCases.DealAttackType });
            list.Add(new Case { Name = "damage-package.deal-starts-listening", Run = DealCases.DealStartsListening });
            list.Add(new Case { Name = "damage-package.deal-inside-reaction-nests", Run = DealCases.DealInsideReactionNests });
            list.Add(new Case { Name = "damage-package.chain-cut", Run = DealCases.ChainCut });
            list.Add(new Case { Name = "damage-package.chain-across-frames", Run = DealCases.ChainAcrossFrames });
            list.Add(new Case { Name = "damage-package.chain-through-on-damaged", Run = DealCases.ChainThroughOnDamaged });
            list.Add(new Case { Name = "death.order", Run = DeathCases.Order });
            list.Add(new Case { Name = "death.self", Run = DeathCases.Self });
            list.Add(new Case { Name = "death.same-player", Run = DeathCases.SamePlayer });
            list.Add(new Case { Name = "death.not-an-end", Run = DeathCases.NotAnEnd });
            list.Add(new Case { Name = "abilities.registered", Run = AbilityCases.Registered });
            list.Add(new Case { Name = "abilities.generic", Run = AbilityCases.Generic });
            list.Add(new Case { Name = "cast.order", Run = AbilityCases.Order });
            list.Add(new Case { Name = "cast.fields", Run = AbilityCases.Fields });
            list.Add(new Case { Name = "cast.ability-owns-what-it-starts", Run = AbilityCases.AbilityOwnsWhatItStarts });
            list.Add(new Case { Name = "cast.next-ends-previous", Run = AbilityCases.NextEndsPrevious });
            list.Add(new Case { Name = "cast.listen", Run = AbilityCases.Listens });
            list.Add(new Case { Name = "cast.ends-with-unit", Run = AbilityCases.EndsWithUnit });
            list.Add(new Case { Name = "cast.other-ability-end-keeps", Run = AbilityCases.OtherAbilityEndKeeps });
            list.Add(new Case { Name = "cast.map-cast-listens", Run = AbilityCases.MapCastListens });
        }

        private static void AddLetterCases(List<Case> list)
        {
            list.Add(new Case { Name = "letters.command-in-other-case", Run = LetterCaseCases.CommandInOtherCase });
            list.Add(new Case { Name = "letters.prefix-name-of-another-length", Run = LetterCaseCases.PrefixNameOfAnotherLength });
            list.Add(new Case { Name = "letters.class-found-in-any-case", Run = LetterCaseCases.ClassFoundInAnyCase });
            list.Add(new Case { Name = "letters.transmission-time", Run = LetterCaseCases.TransmissionTimeByLetters });
            list.Add(new Case { Name = "letters.label-text-cut-at-letters", Run = LetterCaseCases.LabelTextCutAtLetters });
            list.Add(new Case { Name = "letters.file-text-in-bytes", Run = LetterCaseCases.FileTextCountedInBytes });
        }

        private static void AddLast4(List<Case> list)
        {
            list.Add(new Case { Name = "buff.ticks-then-expiry", Run = BuffCases.TicksThenExpiry });
            list.Add(new Case { Name = "buff.refresh", Run = BuffCases.Refresh });
            list.Add(new Case { Name = "buff.separate", Run = BuffCases.Separate });
            list.Add(new Case { Name = "buff.per-source", Run = BuffCases.PerSource });
            list.Add(new Case { Name = "buff.display", Run = BuffCases.Display });
            list.Add(new Case { Name = "buff.unit-ends", Run = BuffCases.UnitEnds });
            list.Add(new Case { Name = "buff.reapply-in-onexpire", Run = BuffCases.ReapplyInOnExpire });
            list.Add(new Case { Name = "buff.until-removed", Run = BuffCases.UntilRemoved });
            list.Add(new Case { Name = "buff.ends-on-death", Run = BuffCases.EndsOnDeath });
            list.Add(new Case { Name = "buff.kept-through-death", Run = BuffCases.KeptThroughDeath });
            list.Add(new Case { Name = "buff.listens-for-death", Run = BuffCases.ListensForDeath });
            list.Add(new Case { Name = "floats.whole-literal", Run = FloatCases.WholeLiteral });
            list.Add(new Case { Name = "floats.no-wrap", Run = FloatCases.NoWrap });
            list.Add(new Case { Name = "floats.folded", Run = FloatCases.Folded });
            list.Add(new Case { Name = "floats.stored", Run = FloatCases.Stored });
            list.Add(new Case { Name = "floats.converted", Run = FloatCases.Converted });
            list.Add(new Case { Name = "floats.bare", Run = FloatCases.Bare });
            list.Add(new Case { Name = "floats.beyond-the-rewrite", Run = FloatCases.Beyond });
            list.Add(new Case { Name = "floats.ints-stay", Run = FloatCases.IntsStay });
            list.Add(new Case { Name = "floats.ints-start-as-integers", Run = FloatCases.IntsStart });
            list.Add(new Case { Name = "floats.made-floats-in-calls", Run = FloatCases.MadeFloatsInCalls });
            list.Add(new Case { Name = "floats.unit-whole-values", Run = FloatCases.UnitWholeValues });
            list.Add(new Case { Name = "text.nullable-concat", Run = TextCases.NullableConcat });
            list.Add(new Case { Name = "text.conditional-access-concat", Run = TextCases.ConditionalAccessConcat });
            list.Add(new Case { Name = "text.nullable-interpolation", Run = TextCases.NullableInterpolation });
            list.Add(new Case { Name = "text.nullable-operands", Run = TextCases.NullableOperands });
            list.Add(new Case { Name = "text.nullable-from-int", Run = TextCases.NullableFromInt });
            list.Add(new Case { Name = "text.nullable-char", Run = TextCases.NullableChar });
            list.Add(new Case { Name = "text.nullable-struct", Run = TextCases.NullableStruct });
            list.Add(new Case { Name = "text.nullable-to-string", Run = TextCases.NullableToString });
            list.Add(new Case { Name = "text.plain", Run = TextCases.Plain });
            list.Add(new Case { Name = "text.nullable-get-value-or-default", Run = TextCases.NullableGetValueOrDefault });
            list.Add(new Case { Name = "text.nullable-enum-to-string", Run = TextCases.NullableEnumToString });
            list.Add(new Case { Name = "collection-expressions.everywhere", Run = CollectionExpressionCases.Everywhere });
            list.Add(new Case { Name = "collection-expressions.spread", Run = CollectionExpressionCases.Spread });
            list.Add(new Case { Name = "templates.static-through-using-static", Run = TemplateCases.StaticThroughUsingStatic });
            list.Add(new Case { Name = "templates.instance-without-receiver", Run = TemplateCases.InstanceWithoutReceiver });
            list.Add(new Case { Name = "templates.instance-put", Run = TemplateCases.InstancePut });
            list.Add(new Case { Name = "strings.escapes", Run = StringCases.Escapes });
            list.Add(new Case { Name = "strings.raw-and-verbatim", Run = StringCases.RawAndVerbatim });
            list.Add(new Case { Name = "strings.utf8", Run = StringCases.Utf8 });
            list.Add(new Case { Name = "strings.interpolated", Run = StringCases.Interpolated });
            list.Add(new Case { Name = "strings.percent", Run = StringCases.Percent });
            list.Add(new Case { Name = "strings.folded", Run = StringCases.Folded });
            list.Add(new Case { Name = "strings.contains-pattern-signs", Run = StringCases.ContainsPatternSigns });
            list.Add(new Case { Name = "conditionals.nullable-first-branch", Run = ConditionalCases.NullableFirstBranch });
            list.Add(new Case { Name = "conditionals.nullable-bool-first-branch", Run = ConditionalCases.NullableBoolFirstBranch });
            list.Add(new Case { Name = "conditionals.struct-type-parameter", Run = ConditionalCases.StructTypeParameter });
            list.Add(new Case { Name = "conditionals.still-right", Run = ConditionalCases.StillRight });
        }

        /// <summary>Adds the cases for 0.10's live destructables and doodads, apart from AddLast, which is at Lua's 200 locals.</summary>
        private static void AddAtApply(List<Case> list)
        {
            list.Add(new Case { Name = "buff.apply-seconds-give-a-length", Run = ApplySecondsCases.GivesALengthToAClassWithNone });
            list.Add(new Case { Name = "buff.apply-seconds-replace-the-duration", Run = ApplySecondsCases.ReplacesTheClassDuration });
            list.Add(new Case { Name = "buff.apply-seconds-refresh", Run = ApplySecondsCases.RefreshTakesTheNewSeconds });
            list.Add(new Case { Name = "buff.apply-seconds-strongest", Run = ApplySecondsCases.StrongestTakesTheSeconds });
            list.Add(new Case { Name = "scope.run-in-order", Run = SequenceCases.RunsInOrder });
            list.Add(new Case { Name = "scope.run-null-waits-an-instant", Run = SequenceCases.NullWaitsAnInstant });
            list.Add(new Case { Name = "scope.run-ends-with-its-scope", Run = SequenceCases.EndsWithItsScope });
            list.Add(new Case { Name = "scope.run-stops", Run = SequenceCases.StopsAndRefusesAnEndedScope });
            list.Add(new Case { Name = "scope.run-error-as-a-timers", Run = SequenceCases.ErrorIsReportedAsATimersAndEnds });
            list.Add(new Case { Name = "scope.run-takes-a-fade", Run = SequenceCases.TakesAFade });
            list.Add(new Case { Name = "scope.run-step-ends-its-sequence", Run = SequenceCases.StepEndsItsSequence });
            list.Add(new Case { Name = "scope.run-step-ends-its-owner", Run = SequenceCases.StepEndsItsOwner });
            list.Add(new Case { Name = "cinematic.scene-skips-itself", Run = SequenceCases.SceneSkipsItself });
            list.Add(new Case { Name = "buff.apply-seconds-refused", Run = ApplySecondsCases.RefusedIsLeftAsItIs });
        }

        private static void AddLiveDestructables(List<Case> list)
        {
            list.Add(new Case { Name = "destructables.gate-open-close", Run = DestructableLiveCases.GateOpenClose });
            list.Add(new Case { Name = "destructables.gate-restore", Run = DestructableLiveCases.GateRestore });
            list.Add(new Case { Name = "destructables.looks", Run = DestructableLiveCases.Looks });
            list.Add(new Case { Name = "destructables.doodad-animations", Run = DestructableLiveCases.DoodadAnimations });
            list.Add(new Case { Name = "destructable.is-tree", Run = DestructableCases.IsTree });
        }

        /// <summary>Adds the cases for what the compiler writes. A function of more than 200 cases does not load: each is a local in its Lua.</summary>
        private static void AddCompiler(List<Case> list)
        {
            list.Add(new Case { Name = "compiler.out-discard-lambda", Run = CompilerCases.OutDiscardLambda });
            list.Add(new Case { Name = "compiler.patterns.is-parentheses", Run = PatternCases.IsParentheses });
            list.Add(new Case { Name = "compiler.patterns.type-names", Run = PatternCases.TypeNames });
            list.Add(new Case { Name = "compiler.patterns.not-in-property", Run = PatternCases.NotInProperty });
            list.Add(new Case { Name = "compiler.patterns.extended-property", Run = PatternCases.ExtendedProperty });
            list.Add(new Case { Name = "compiler.patterns.positional-on-value", Run = PatternCases.PositionalOnValue });
            list.Add(new Case { Name = "compiler.return-last-in-loop", Run = CompilerCases.ReturnLastInLoop });
            list.Add(new Case { Name = "compiler.continue-in-switch", Run = CompilerCases.ContinueInSwitch });
            list.Add(new Case { Name = "compiler.primary-constructors", Run = CompilerCases.PrimaryConstructors });
            list.Add(new Case { Name = "compiler.initializer-temporaries", Run = CompilerCases.InitializerTemporaries });
            list.Add(new Case { Name = "compiler.foreach-disposes", Run = CompilerCases.ForeachDisposes });
            list.Add(new Case { Name = "compiler.private-base-fields", Run = CompilerCases.PrivateBaseFields });
            list.Add(new Case { Name = "compiler.local-function-before-declaration", Run = CompilerCases.LocalFunctionBeforeDeclaration });
            list.Add(new Case { Name = "compiler.using-declaration-returns", Run = CompilerCases.UsingDeclarationReturns });
            list.Add(new Case { Name = "compiler.two-using-declarations", Run = CompilerCases.TwoUsingDeclarations });
            list.Add(new Case { Name = "compiler.usings-in-one-statement", Run = UsingCases.InOneStatement });
            list.Add(new Case { Name = "compiler.nullable-equals-null", Run = CompilerCases.NullableEqualsNull });
            list.Add(new Case { Name = "compiler.switch-statement-patterns", Run = CompilerCases.SwitchStatementPatterns });
            list.Add(new Case { Name = "compiler.negated-negative-constant", Run = CompilerCases.NegatedNegativeConstant });
            list.Add(new Case { Name = "compiler.compound-conditional", Run = CompilerCases.CompoundConditional });
            list.Add(new Case { Name = "compiler.using-then-local-function-in-loop", Run = CompilerCases.UsingThenLocalFunctionInLoop });
            list.Add(new Case { Name = "compiler.generic-local-function", Run = CompilerCases.GenericLocalFunction });
            list.Add(new Case { Name = "compiler.named-argument-order", Run = CompilerCases.NamedArgumentOrder });
            list.Add(new Case { Name = "compiler.shift-left-count", Run = CompilerCases.ShiftLeftCount });
            list.Add(new Case { Name = "compiler.unsigned-shift", Run = CompilerCases.UnsignedShift });
            list.Add(new Case { Name = "compiler.generic-base-from-another-namespace", Run = CompilerCases.GenericBaseFromAnotherNamespace });
            list.Add(new Case { Name = "compiler.local-named-like-member", Run = CompilerCases.LocalNamedLikeMember });
            list.Add(new Case { Name = "compiler.private-static-through-class", Run = CompilerCases.PrivateStaticThroughClass });
            list.Add(new Case { Name = "compiler.left-out-defaults", Run = CompilerCases.LeftOutDefaults });
            list.Add(new Case { Name = "compiler.integer-made-float", Run = CompilerCases.IntegerMadeFloat });
            list.Add(new Case { Name = "compiler.type-parameter-copies", Run = CompilerCases.TypeParameterCopies });
            list.Add(new Case { Name = "compiler.overriding-field-event", Run = CompilerCases.OverridingFieldEvent });
            list.Add(new Case { Name = "compiler.members-named-like-core-keys", Run = CompilerCases.MembersNamedLikeCoreKeys });
            list.Add(new Case { Name = "compiler.nullable-parameter-operator", Run = CompilerCases.NullableParameterOperator });
            list.Add(new Case { Name = "compiler.own-interpolation-handler", Run = CompilerCases.OwnInterpolationHandler });
            list.Add(new Case { Name = "compiler.derived-record-deconstruct", Run = CompilerCases.DerivedRecordDeconstruct });
            list.Add(new Case { Name = "compiler.append-with-provider", Run = CompilerCases.AppendWithProvider });
            list.Add(new Case { Name = "compiler.record-renamed-names", Run = CompilerCases.RecordRenamedNames });
            list.Add(new Case { Name = "compiler.primary-parameter-key-names", Run = CompilerCases.PrimaryParameterKeyNames });
            list.Add(new Case { Name = "compiler.types-in-record", Run = CompilerCases.TypesInRecord });
            list.Add(new Case { Name = "compiler.generic-own-statics", Run = CompilerCases.GenericOwnStatics });
            list.Add(new Case { Name = "compiler.nested-and-enum-key-names", Run = CompilerCases.NestedAndEnumKeyNames });
            list.Add(new Case { Name = "compiler.boxed-joined-as-text", Run = CompilerCases.BoxedJoinedAsText });
            list.Add(new Case { Name = "compiler.generic-self-naming", Run = CompilerCases.GenericSelfNaming });
            list.Add(new Case { Name = "compiler.generic-nested-reads-outer", Run = CompilerCases.GenericNestedReadsOuter });
            list.Add(new Case { Name = "compiler.primary-parameter-non-literal-default", Run = CompilerCases.PrimaryParameterNonLiteralDefault });
            list.Add(new Case { Name = "compiler.static-method-read-as-delegate", Run = CompilerCases.StaticMethodReadAsDelegate });
            list.Add(new Case { Name = "compiler.nested-method-named-like-outer", Run = CompilerCases.NestedMethodNamedLikeOuter });
            list.Add(new Case { Name = "compiler.growing-type-argument", Run = CompilerCases.GrowingTypeArgument });
            list.Add(new Case { Name = "compiler.library.wide-char-letters", Run = CompilerCases.WideCharLetters });
            list.Add(new Case { Name = "compiler.library.wide-char-classes", Run = CompilerCases.WideCharClasses });
            list.Add(new Case { Name = "compiler.forms.patterns", Run = FormCases.Patterns });
            list.Add(new Case { Name = "compiler.forms.struct-copies", Run = FormCases.StructCopies });
            list.Add(new Case { Name = "compiler.forms.struct-stores", Run = FormCases.StructStores });
            list.Add(new Case { Name = "compiler.forms.tuples", Run = FormCases.Tuples });
            list.Add(new Case { Name = "compiler.forms.declarations", Run = FormCases.Declarations });
            list.Add(new Case { Name = "compiler.forms.ranges", Run = FormCases.Ranges });
            list.Add(new Case { Name = "compiler.forms.ref-elements", Run = FormCases.RefElements });
        }

        /// <summary>Adds the cases for what the compiler writes. A function of more than 200 cases does not load: each is a local in its Lua.</summary>
        private static void AddCompiler2(List<Case> list)
        {
            list.Add(new Case { Name = "compiler.forms.params", Run = FormCases.Params });
            list.Add(new Case { Name = "compiler.forms.resized-bound-list", Run = FormCases.ResizedBoundList });
            list.Add(new Case { Name = "compiler.forms.resized-bound-list-break", Run = FormCases.ResizedBoundListBreak });
            list.Add(new Case { Name = "compiler.forms.resized-bound-read-only", Run = FormCases.ResizedBoundReadOnly });
            list.Add(new Case { Name = "compiler.forms.resized-bound-queue", Run = FormCases.ResizedBoundQueue });
            list.Add(new Case { Name = "compiler.forms.resized-bound-stack", Run = FormCases.ResizedBoundStack });
            list.Add(new Case { Name = "compiler.forms.resized-bound-set", Run = FormCases.ResizedBoundSet });
            list.Add(new Case { Name = "compiler.forms.resized-bound-dictionary", Run = FormCases.ResizedBoundDictionary });
            list.Add(new Case { Name = "compiler.forms.many-members", Run = FormCases.ManyMembers });
            list.Add(new Case { Name = "compiler.forms.tuple-arities", Run = FormCases.TupleArities });
            list.Add(new Case { Name = "compiler.forms.strings", Run = FormCases.Strings });
            list.Add(new Case { Name = "compiler.forms.boxed-text", Run = FormCases.BoxedText });
            list.Add(new Case { Name = "compiler.forms.catches", Run = FormCases.Catches });
            list.Add(new Case { Name = "compiler.forms.checked", Run = FormCases.Checked });
            list.Add(new Case { Name = "compiler.forms.int-minimum", Run = FormCases.IntMinimum });
            list.Add(new Case { Name = "compiler.forms.core-int-minimum", Run = FormCases.CoreIntMinimum });
            list.Add(new Case { Name = "compiler.forms.generic-method-groups", Run = FormCases.GenericMethodGroups });
            list.Add(new Case { Name = "compiler.forms.logic-grouping", Run = FormCases.LogicGrouping });
            list.Add(new Case { Name = "compiler.forms.out-across-or", Run = FormCases.OutAcrossOr });
            list.Add(new Case { Name = "compiler.forms.pattern-after-or", Run = FormCases.PatternAfterOr });
            list.Add(new Case { Name = "compiler.forms.cast-calls-in-a-row", Run = FormCases.CastCallsInARow });
            list.Add(new Case { Name = "compiler.forms.interpolated-operators", Run = FormCases.InterpolatedOperators });
            list.Add(new Case { Name = "compiler.forms.method-group-of-a-call", Run = FormCases.MethodGroupOfACall });
            list.Add(new Case { Name = "compiler.forms.const-numbers", Run = FormCases.ConstNumbers });
            list.Add(new Case { Name = "compiler.forms.enum-text", Run = FormCases.EnumText });
            list.Add(new Case { Name = "compiler.forms.handle-casts", Run = FormCases.HandleCasts });
            list.Add(new Case { Name = "compiler.forms.silent", Run = FormCases.Silent });
            list.Add(new Case { Name = "compiler.forms.goto-labels-words-of-lua", Run = GotoLabelCases.WordsOfLua });
            list.Add(new Case { Name = "compiler.forms.goto-labels-keywords-of-lua", Run = GotoLabelCases.KeywordsOfLua });
            list.Add(new Case { Name = "compiler.forms.goto-labels-of-the-compiler", Run = GotoLabelCases.LabelsOfTheCompiler });
            list.Add(new Case { Name = "compiler.library.collections", Run = LibraryCases.Collections });
            list.Add(new Case { Name = "compiler.library.linq", Run = LibraryCases.Linq });
            list.Add(new Case { Name = "compiler.library.text", Run = LibraryCases.Text });
            list.Add(new Case { Name = "compiler.library.numbers", Run = LibraryCases.Numbers });
            list.Add(new Case { Name = "compiler.library.types", Run = LibraryCases.Types });
            list.Add(new Case { Name = "compiler.library.forms", Run = LibraryCases.Forms });
            list.Add(new Case { Name = "compiler.library.split-empty-text", Run = LibraryCases.SplitEmptyText });
            list.Add(new Case { Name = "compiler.library.split-empty-among-separators", Run = LibraryCases.SplitEmptyAmongSeparators });
            list.Add(new Case { Name = "compiler.library.last-index-of-empty", Run = LibraryCases.LastIndexOfEmpty });
            list.Add(new Case { Name = "compiler.library.split-chars", Run = LibraryCases.SplitChars });
            list.Add(new Case { Name = "compiler.library.last-index-of-overlap", Run = LibraryCases.LastIndexOfOverlap });
            list.Add(new Case { Name = "compiler.library.split-trim-entries", Run = LibraryCases.SplitTrimEntries });
            list.Add(new Case { Name = "compiler.library.split-white-space", Run = LibraryCases.SplitWhiteSpace });
            list.Add(new Case { Name = "compiler.library.split-earliest-text", Run = LibraryCases.SplitEarliestText });
            list.Add(new Case { Name = "compiler.library.split-count", Run = LibraryCases.SplitCount });
            list.Add(new Case { Name = "compiler.library.replace-comparison", Run = LibraryCases.ReplaceComparison });
            list.Add(new Case { Name = "compiler.library.empty-char-sets", Run = LibraryCases.EmptyCharSets });
            list.Add(new Case { Name = "compiler.library.span-char-sets", Run = LibraryCases.SpanCharSets });
            list.Add(new Case { Name = "compiler.library.char-text", Run = LibraryCases.CharText });
            list.Add(new Case { Name = "compiler.library.join-null-item", Run = LibraryCases.JoinNullItem });
            list.Add(new Case { Name = "compiler.library.take-last-past-count", Run = LibraryCases.TakeLastPastCount });
            list.Add(new Case { Name = "compiler.library.format-provider", Run = LibraryCases.FormatProvider });
            list.Add(new Case { Name = "compiler.library.type-names", Run = LibraryCases.TypeNames });
            list.Add(new Case { Name = "compiler.library.string-order", Run = LibraryCases.StringOrder });
            list.Add(new Case { Name = "compiler.library.record-text", Run = LibraryCases.RecordText });
            list.Add(new Case { Name = "compiler.library.anonymous-hash", Run = LibraryCases.AnonymousHash });
            list.Add(new Case { Name = "compiler.library.negative-zero-parse", Run = LibraryCases.NegativeZeroParse });
            list.Add(new Case { Name = "compiler.library.wide-char-joined", Run = LibraryCases.WideCharJoined });
            list.Add(new Case { Name = "compiler.library.bad-string-comparison", Run = LibraryCases.BadStringComparison });
            list.Add(new Case { Name = "compiler.library.latin-white-space", Run = LibraryCases.LatinWhiteSpace });
            list.Add(new Case { Name = "compiler.library.span-forms", Run = LibraryCases.SpanForms });
            list.Add(new Case { Name = "compiler.struct-equals-null", Run = CompilerEvaluationCases.StructEqualsNull });
            list.Add(new Case { Name = "compiler.compound-target-once", Run = CompilerEvaluationCases.CompoundTargetOnce });
            list.Add(new Case { Name = "compiler.string-starting-text-set-to-null", Run = CompilerEvaluationCases.StringStartingTextSetToNull });
            list.Add(new Case { Name = "compiler.get-only-override-set-in-constructor", Run = CompilerEvaluationCases.GetOnlyOverrideSetInConstructor });
            list.Add(new Case { Name = "compiler.partial-call-dropped", Run = CompilerEvaluationCases.PartialCallDropped });
            list.Add(new Case { Name = "compiler.out-variable-in-or-chain", Run = SilentFormCases.OutVariableInOrChain });
            list.Add(new Case { Name = "compiler.abstract-property-read", Run = SilentFormCases.AbstractPropertyRead });
            list.Add(new Case { Name = "compiler.count-loop-changed-through-something-else", Run = SilentFormCases.CountLoopChangedThroughSomethingElse });
            list.Add(new Case { Name = "compiler.using-later-value-throws", Run = SilentFormCases.UsingLaterValueThrows });
            list.Add(new Case { Name = "compiler.null-in-text-chain", Run = SilentFormCases.NullInTextChain });
            list.Add(new Case { Name = "compiler.generic-nested-accessors", Run = SilentFormCases.GenericNestedAccessors });
            list.Add(new Case { Name = "compiler.interface-declared-inside", Run = SilentFormCases.InterfaceDeclaredInside });
            list.Add(new Case { Name = "compiler.count-loop-kills-in-body", Run = SilentFormCases.CountLoopKillsInBody });
            list.Add(new Case { Name = "compiler.struct-copies", Run = SilentFormCases.StructCopies });
            list.Add(new Case { Name = "compiler.anonymous-object-text", Run = SilentFormCases.AnonymousObjectText });
            list.Add(new Case { Name = "compiler.record-text", Run = SilentFormCases.RecordText });
            list.Add(new Case { Name = "compiler.record-parameter-named-like-inherited", Run = SilentFormCases.RecordParameterNamedLikeInherited });
            list.Add(new Case { Name = "compiler.enum-and-char-cast-to-box", Run = SilentFormCases.EnumAndCharCastToBox });
            list.Add(new Case { Name = "compiler.exponent-text", Run = SilentFormCases.ExponentText });
            list.Add(new Case { Name = "compiler.span-to-string", Run = SilentFormCases.SpanToString });
            list.Add(new Case { Name = "compiler.type-named-like-key", Run = SilentFormCases.TypeNamedLikeKey });
            list.Add(new Case { Name = "compiler.nullable-selector-linq", Run = SilentFormCases.NullableSelectorLinq });
            list.Add(new Case { Name = "compiler.compare-to-gives-difference", Run = SilentFormCases.CompareToGivesDifference });
            list.Add(new Case { Name = "compiler.equals-of-other-types", Run = SilentFormCases.EqualsOfOtherTypes });
            list.Add(new Case { Name = "compiler.least-value-divided-by-minus-one", Run = SilentFormCases.LeastValueDividedByMinusOne });
            list.Add(new Case { Name = "compiler.nested-reads-outer-statics", Run = SilentFormCases.NestedReadsOuterStatics });
            list.Add(new Case { Name = "compiler.anonymous-object-shapes", Run = SilentFormCases.AnonymousObjectShapes });
            list.Add(new Case { Name = "compiler.outer-constructor-uses-nested-type", Run = SilentFormCases.OuterConstructorUsesNestedType });
            list.Add(new Case { Name = "flags.core-enum", Run = FlagCases.CoreEnum });
            list.Add(new Case { Name = "flags.ignored-enum", Run = FlagCases.IgnoredEnum });
            list.Add(new Case { Name = "flags.top-bits", Run = FlagCases.TopBits });
        }

        /// <summary>
        /// Runs a case on its world, and fails it when a development build reported a change of the game inside Local.For
        /// (Local.Changed) that the case did not mean: only the local.guard cases make one on purpose.
        /// </summary>
        public static void Run(Case testCase, FakeWorld world)
        {
            testCase.Run(world);
            if (!testCase.Name.StartsWith("local.guard.", StringComparison.Ordinal))
            {
                foreach (var line in world.Logged)
                {
                    if (line.Contains("inside Local.For, on one machine only"))
                    {
                        throw new ExpectationFailed(line);
                    }
                }
            }
        }

        /// <summary>
        /// Whether a case name is in a filter: the filter is empty (every case), or a list of names and prefixes with commas
        /// between, and a name is in it when it is one of them or starts with one (<c>unit.</c> is every case of that group).
        /// </summary>
        public static bool InFilter(string name, string filter)
        {
            if (string.IsNullOrEmpty(filter))
            {
                return true;
            }

            foreach (var part in filter.Split(','))
            {
                var wanted = part.Trim();
                if (wanted.Length > 0 && name.StartsWith(wanted, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The filter the Lua test host sets before the map's entry runs (the global MoonwellCaseFilter); empty on .NET and for a full run.</summary>
        /// @CSharpLua.Template = "(rawget(_G, 'MoonwellCaseFilter') or '')"
        public static string CaseFilter()
        {
            return string.Empty;
        }

        /// <summary>Runs every case on a fresh world, and returns a PASS or FAIL line for each, then DONE. Only the cases in CaseFilter() run when the Lua host set one.</summary>
        public static List<string> RunAll()
        {
            var lines = new List<string>();
            var filter = CaseFilter();
            var cases = new List<Case>();
            foreach (var one in All())
            {
                if (InFilter(one.Name, filter))
                {
                    cases.Add(one);
                }
            }

            foreach (var testCase in cases)
            {
                var world = FakeWorld.Install();
                try
                {
                    Run(testCase, world);
                    lines.Add("PASS " + testCase.Name);
                }
                catch (Exception error)
                {
                    lines.Add("FAIL " + testCase.Name + ": " + error.Message);
                }
            }

            lines.Add("DONE " + cases.Count);
            return lines;
        }

        /// <summary>The map's entry point: prints every line of RunAll.</summary>
        public static void Main()
        {
            foreach (var line in RunAll())
            {
                Emit(line);
            }
        }

        // Writes one line of output; in Lua this is the print global, which the Lua test host captures.
        /// @CSharpLua.Template = "print({0})"
        public static void Emit(string line)
        {
            Console.WriteLine(line);
        }
    }
}
