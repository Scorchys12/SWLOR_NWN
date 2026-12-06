using System;
using System.Collections.Generic;
using SWLOR.Game.Server.Core;
using SWLOR.Game.Server.Service;
using SWLOR.Game.Server.Service.AnimationService;
using SWLOR.Game.Server.Service.LogService;
using SWLOR.NWN.API.NWScript.Enum;

namespace SWLOR.Game.Server.Feature
{
    public static class HighcrestLibraryPupils
    {
        private const int DawnHour = 6;
        private const int MeditationHour = 13;
        private const int ConversationHour = 14;
        private const int DuskHour = 18;
        private const float ArrivalDistance = 0.8f;
        private const int SparringInterval = 4;
        private const int MeditationDuration = 6;
        private const int FarewellFirstLineSecond = 2;
        private const int FarewellReplySecond = 6;
        private const int FarewellBowSecond = 10;
        private const int FarewellDepartureSecond = 13;

        private static readonly string[] PracticeExchange =
        {
            "Ready to take the first form again?",
            "Ready. This time, give me a moment to answer."
        };

        internal static IReadOnlyList<string> StreetAndHallRoute { get; } = new[]
        {
            "hc_pupil_sg_01",
            "hc_pupil_sg_02",
            "hc_pupil_sg_portal",
            "hc_pupil_hc_portal",
            "WP_eshan_mcityside2",
            "es_monk_path_hc_01",
            "es_monk_path_hc_02",
            "es_monk_path_hc_03",
            "hc_pupil_hc_turn",
            "hc_pupil_hc_arch",
            "hc_library_out",
            "hc_pupil_hc_door",
            "hc_pupil_lib_door",
            "hc_library_in",
            "hc_pupil_lib_hall",
            "hc_pupil_lib_gap",
            "hc_pupil_lib_floor"
        };

        private static IDisposable _schedule;

        [NWNEventHandler(ScriptName.OnModuleLoad)]
        public static void Start()
        {
            _schedule?.Dispose();
            _schedule = null;

            if (!GetIsObjectValid(Area.GetAreaByResref("pw_sc_hclibrary")))
                return;

            var street = ResolveWaypoints(StreetAndHallRoute);
            var endpoints = ResolveWaypoints(new[]
            {
                "hc_pupil_home_1", "hc_pupil_home_2", "hc_pupil_mat_1", "hc_pupil_mat_2"
            });
            if (street == null || endpoints == null)
                return;

            var pupils = new[]
            {
                new HighcrestLibraryPupil("hc_pupil_neris", endpoints[0], street, endpoints[2]),
                new HighcrestLibraryPupil("hc_pupil_davin", endpoints[1], street, endpoints[3])
            };
            var beat = 0;
            var attackerIndex = 0;
            var meditationTicks = 0;
            var nextExchangeLine = 0;
            (int Year, int Month, int Day) exchangeDate = default;
            (int Year, int Month, int Day)? lastSparringDate = null;
            (int Year, int Month, int Day)? farewellDate = null;
            var farewellSecond = -1;

            _schedule = Scheduler.ScheduleRepeating(() =>
            {
                var hour = GetTimeHour();
                if (hour != DuskHour)
                    farewellSecond = -1;
                else if (lastSparringDate is { } today && today == GetInGameDate() &&
                         HoldForFarewell(pupils, today, ref farewellDate, ref farewellSecond))
                    return;

                var daylight = IsPracticeHours(hour);
                var bothReady = true;
                var transferred = false;
                foreach (var pupil in pupils)
                    if (!FollowSchedule(pupil, daylight, ref transferred))
                        bothReady = false;

                if (meditationTicks > 0)
                    meditationTicks--;

                if (!bothReady)
                {
                    beat = 0;
                    return;
                }

                if (hour == MeditationHour)
                {
                    beat = 0;
                    if (meditationTicks == 0)
                    {
                        FaceEachOther(pupils[0].Creature, pupils[1].Creature);
                        foreach (var pupil in pupils)
                            AssignCommand(pupil.Creature, () => ActionPlayAnimation(Animation.LoopingMeditate, 1f, MeditationDuration));
                        meditationTicks = MeditationDuration;
                    }
                    return;
                }

                if (meditationTicks > 0 || ++beat < SparringInterval)
                    return;

                beat = 0;
                if (hour >= ConversationHour)
                {
                    var conversationDate = GetInGameDate();
                    if (conversationDate != exchangeDate)
                    {
                        exchangeDate = conversationDate;
                        nextExchangeLine = 0;
                    }

                    if (nextExchangeLine < PracticeExchange.Length)
                    {
                        var speakerIndex = nextExchangeLine % pupils.Length;
                        Talk(pupils[speakerIndex].Creature, pupils[1 - speakerIndex].Creature, PracticeExchange[nextExchangeLine]);
                        nextExchangeLine++;
                        return;
                    }
                }

                Spar(pupils[attackerIndex].Creature, pupils[1 - attackerIndex].Creature);
                attackerIndex = 1 - attackerIndex;
                lastSparringDate = GetInGameDate();
            }, TimeSpan.FromSeconds(1));
        }

        internal static bool IsPracticeHours(int hour) => hour >= DawnHour && hour < DuskHour;

        private static (int Year, int Month, int Day) GetInGameDate() =>
            (GetCalendarYear(), GetCalendarMonth(), GetCalendarDay());

        private static bool HoldForFarewell(
            HighcrestLibraryPupil[] pupils,
            (int Year, int Month, int Day) today,
            ref (int Year, int Month, int Day)? farewellDate,
            ref int farewellSecond)
        {
            if (farewellDate != today)
            {
                farewellDate = today;
                farewellSecond = GetTimeMinute() == 0 ? 0 : -1;
            }

            if (farewellSecond < 0 || farewellSecond >= FarewellDepartureSecond ||
                !CanFinishPractice(pupils[0]) || !CanFinishPractice(pupils[1]))
            {
                farewellSecond = -1;
                return false;
            }

            var cue = farewellSecond++;
            if (cue != FarewellFirstLineSecond && cue != FarewellReplySecond && cue != FarewellBowSecond)
                return true;

            var neris = pupils[0].Creature;
            var davin = pupils[1].Creature;
            if (GetCurrentAction(neris) != ActionType.Invalid || GetCurrentAction(davin) != ActionType.Invalid)
            {
                farewellSecond = -1;
                return false;
            }

            switch (cue)
            {
                case FarewellFirstLineSecond:
                    Talk(neris, davin, "Good spar, Davin.");
                    break;
                case FarewellReplySecond:
                    Talk(davin, neris, "Good spar, Neris. I hope to see you again tomorrow.");
                    break;
                case FarewellBowSecond:
                    FaceEachOther(neris, davin);
                    AssignCommand(neris, () => ActionPlayAnimation(Animation.FireForgetBow));
                    AssignCommand(davin, () => ActionPlayAnimation(Animation.FireForgetBow));
                    break;
            }

            return true;
        }

        private static bool CanFinishPractice(HighcrestLibraryPupil pupil)
        {
            var creature = pupil.Creature;
            var mat = pupil.Route[pupil.Route.Length - 1];
            return IsAvailable(creature) && GetArea(creature) == GetArea(mat) &&
                   GetDistanceBetween(creature, mat) <= ArrivalDistance;
        }

        private static bool IsAvailable(uint creature) =>
            GetIsObjectValid(creature) && !GetIsDMPossessed(creature) && !GetIsDead(creature) &&
            !GetIsInCombat(creature) && GetCommandable(creature) && !IsInConversation(creature);

        private static uint[] ResolveWaypoints(IReadOnlyList<string> tags)
        {
            var points = new uint[tags.Count];
            for (var index = 0; index < tags.Count; index++)
            {
                var tag = tags[index];
                var point = GetObjectByTag(tag);
                if (!GetIsObjectValid(point) || GetObjectType(point) != ObjectType.Waypoint ||
                    GetIsObjectValid(GetObjectByTag(tag, 1)))
                {
                    Log.Write(LogGroup.Error, $"Highcrest pupil route requires one waypoint tagged '{tag}'.");
                    return null;
                }
                points[index] = point;
            }
            return points;
        }

        private static bool FollowSchedule(HighcrestLibraryPupil pupil, bool daylight, ref bool transferred)
        {
            if (!GetIsObjectValid(pupil.Creature))
            {
                if (!daylight)
                    return false;

                pupil.Creature = CreateObject(ObjectType.Creature, pupil.Resref, GetLocation(pupil.Route[0]));
                pupil.Direction = 1;
                pupil.TargetIndex = 1;
                pupil.WalkTarget = OBJECT_INVALID;
                if (!GetIsObjectValid(pupil.Creature))
                    return false;
            }

            var creature = pupil.Creature;
            if (!IsAvailable(creature))
                return false;

            var direction = daylight ? 1 : -1;
            var lastIndex = pupil.Route.Length - 1;
            if (pupil.Direction != direction)
            {
                StopWalking(pupil);
                pupil.Direction = direction;
                // Return to the last passage or corner before reversing through it.
                pupil.TargetIndex = Math.Clamp(pupil.TargetIndex + direction, 0, lastIndex);
            }

            var target = pupil.Route[pupil.TargetIndex];
            var area = GetArea(creature);
            if (GetArea(target) != area)
            {
                var previousIndex = pupil.TargetIndex - direction;
                if (previousIndex < 0 || previousIndex > lastIndex)
                    return false;

                var departure = pupil.Route[previousIndex];
                if (GetArea(departure) != area)
                    return false;
                if (GetDistanceBetween(creature, departure) > ArrivalDistance)
                    Walk(pupil, departure);
                else if (!transferred)
                {
                    StopWalking(pupil);
                    AssignCommand(creature, () => JumpToLocation(GetLocation(target)));
                    transferred = true;
                }
                return false;
            }

            if (GetDistanceBetween(creature, target) > ArrivalDistance)
            {
                Walk(pupil, target);
                return false;
            }

            StopWalking(pupil);
            if (daylight && pupil.TargetIndex == lastIndex)
                return GetCurrentAction(creature) == ActionType.Invalid;

            if (!daylight && pupil.TargetIndex == 0)
            {
                DestroyObject(creature);
                pupil.Creature = OBJECT_INVALID;
                return false;
            }

            pupil.TargetIndex += direction;
            return false;
        }

        private static void Walk(HighcrestLibraryPupil pupil, uint waypoint)
        {
            var creature = pupil.Creature;
            var position = GetPosition(creature);
            var action = GetCurrentAction(creature);

            if (action == ActionType.MoveToPoint && GetIsObjectValid(pupil.WalkTarget))
            {
                if (pupil.WalkTarget == waypoint)
                {
                    if (System.Numerics.Vector3.DistanceSquared(position, pupil.LastPosition) >= 0.2f * 0.2f)
                    {
                        pupil.LastPosition = position;
                        pupil.StillTicks = 0;
                    }

                    if (++pupil.StillTicks < 6)
                        return;
                }
                StopWalking(pupil);
            }
            else if (action != ActionType.Invalid)
            {
                return;
            }

            pupil.WalkTarget = waypoint;
            pupil.LastPosition = position;
            pupil.StillTicks = 0;
            AssignCommand(creature, () => ActionMoveToLocation(GetLocation(waypoint)));
        }

        private static void StopWalking(HighcrestLibraryPupil pupil)
        {
            if (GetIsObjectValid(pupil.WalkTarget) && GetCurrentAction(pupil.Creature) == ActionType.MoveToPoint)
                ClearAllActions(false, pupil.Creature);

            pupil.WalkTarget = OBJECT_INVALID;
        }

        private static void Spar(uint attacker, uint partner)
        {
            FaceEachOther(attacker, partner);
            NamedAnimation.Play(attacker, AuthoredAnimation.Jab);
            AssignCommand(partner, () => ActionPlayAnimation(Animation.FireForgetDodgeSide));
        }

        private static void Talk(uint speaker, uint partner, string line)
        {
            FaceEachOther(speaker, partner);
            AssignCommand(speaker, () =>
            {
                SpeakString(line);
                ActionPlayAnimation(Animation.LoopingTalkNormal, 1f, 3f);
            });
        }

        private static void FaceEachOther(uint first, uint second)
        {
            SetFacingPoint(GetPosition(second), first);
            SetFacingPoint(GetPosition(first), second);
        }
    }
}
