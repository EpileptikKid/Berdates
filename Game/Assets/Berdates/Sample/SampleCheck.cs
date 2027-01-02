using System;
using System.Collections;
using System.IO;
using Berdates.Unity;
using UnityEngine;
using UnityEngine.UIElements;

namespace Berdates.Sample
{
    // Runs only when explicitly requested. Save checks use a separate temporary slot.
    public static class SampleCheck
    {
        // Walk both branches with the ordinary controller. The crowd stays at its starting marks.
        public static IEnumerator CheckBankRoutes(StreetDemo street, Action<string> capture)
        {
            var walker = street.Walker;
            var start = walker.Position;
            var label = street.GetComponent<UIDocument>().rootVisualElement.Q<Label>("street-name");
            const float lane = .34f, dt = 1f / 60f;
            int ticks = 0;
            bool timing = false;
            void Walk(float x, float z, bool allowBank = false)
            {
                for (int tick = 0; tick < 1200; ++tick)
                {
                    var point = walker.Position;
                    if (!street.Walking || Mathf.Abs(point.y) > .08f)
                        throw new InvalidOperationException("Lost walk or footing at " + point);
                    if (!allowBank && (street.CurrentPlace == Promenade.Place.Bank || street.CurrentPlace == Promenade.Place.Lookout))
                        throw new InvalidOperationException("Direct route visited the bank at " + point);
                    var delta = new Vector2(x-point.x,z-point.z);
                    if (delta.sqrMagnitude < .0001f) return;
                    walker.Move(delta / (FirstPersonWalk.WalkSpeed*dt),Vector2.zero,false,dt);
                    if (timing)
                    {
                        ++ticks;
                        street.AdvanceClock(1d / 60);
                    }
                }
                throw new InvalidOperationException($"Blocked going to {x}, {z} at {walker.Position}");
            }
            void Look(float yaw, float pitch) => walker.Move(Vector2.zero,new Vector2(yaw,pitch),false,dt);

            Walk(lane,start.z);
            Walk(lane,32.6f);
            Look(-40,17);
            yield return null;
            yield return null;
            capture?.Invoke("StreetClock");
            Look(40,-17);
            Walk(lane,34.65f);
            Walk(-2.35f,34.65f);
            Look(-20,50);
            yield return null;
            yield return null;
            if (street.CurrentPlace != Promenade.Place.Meeting || label.text != "Під годинником")
                throw new InvalidOperationException("Missing independent meeting point");
            if (street.VisitedBank || street.SunsetCount != 0)
                throw new InvalidOperationException("The clock route must not grant a visit");
            capture?.Invoke("MeetingPoint");
            var skipped = CheckWalkDialogue(street, Encounter.Walk.Skipped, "ask_sketch", "sketch", capture);
            while (skipped.MoveNext()) yield return null;
            Look(20,-50);
            Walk(lane,34.65f);
            Walk(lane,23.55f);
            Look(38,3);
            yield return null;
            yield return null;
            capture?.Invoke("BankTurn");
            Look(-38,-3);
            Walk(lane,28);
            Walk(3.7f,28,true);
            Look(54,-4);
            yield return null;
            yield return null;
            if (street.CurrentPlace != Promenade.Place.Bank || label.text != "Біля води")
                throw new InvalidOperationException("Expected the bank entrance");
            capture?.Invoke("Willow");
            var shadows = CheckShadows(street, capture);
            while (shadows.MoveNext()) yield return null;
            Look(-54,4);
            Walk(4.32f,28,true);
            Look(25,10);
            street.SkipToNextLight(); // 20:48 behind the trunk
            float until = Time.time + 1;
            while (Time.time < until) yield return null;
            if (!street.VisitedBank || street.SunsetId != null)
                throw new InvalidOperationException("The willow should block the sunset");
            capture?.Invoke("SunsetBlocked");
            Look(-25,-10);
            street.SkipToNextLight(); // 23:00
            street.SkipToNextLight(); // 14:00
            Walk(9.35f,28,true);
            Walk(9.35f,30.95f,true);
            Walk(7.05f,30.95f,true);
            Look(12,0);
            yield return null;
            yield return null;
            if (street.CurrentPlace != Promenade.Place.Lookout || label.text != "Лавка під вербою")
                throw new InvalidOperationException("Missing lookout beside the bench");
            var camera = Camera.main;
            if (Physics.Raycast(camera.transform.position,camera.transform.forward,30))
                throw new InvalidOperationException("Obstructed view from the bank");
            until = Time.time + 1;
            while (Time.time < until) yield return null;
            if (!street.VisitedBank || street.SunsetId != null)
                throw new InvalidOperationException("Daytime must grant only a visit");
            var visited = CheckWalkDialogue(street, Encounter.Walk.Daytime, "mention_visit", "visit", capture);
            while (visited.MoveNext()) yield return null;
            street.SkipToNextLight(); // 19:30
            yield return null;
            yield return null;
            capture?.Invoke("Horizon");
            var observation = CheckObservation(street, capture);
            while (observation.MoveNext()) yield return null;
            var pace = CheckPace(street, capture);
            while (pace.MoveNext()) yield return null;
            Look(-12,0);

            // Same route, departure and voluntary stop. Keep the return walk outside the trial.
            int firstTicks = 0;
            foreach (int minutes in new[] { 12, 24 })
            {
                if (minutes == 24)
                {
                    street.TogglePace();
                    for (int i = 0; i < 4; ++i) street.SkipToNextLight();
                }
                long departure = street.WorldSeconds;
                if (departure % 86400 != 70200 || street.MinutesPerDay != minutes)
                    throw new InvalidOperationException("P2: wrong departure or pace");
                street.AdvanceClock(5);
                street.SetPhone(true);
                yield return null;
                CheckFrozen(street);
                street.SetPhone(false);
                yield return null;
                street.SetPaused(true);
                yield return null;
                CheckFrozen(street);
                street.SetPaused(false);
                yield return null;
                ticks = 0;
                timing = true;
                Walk(9.35f,30.95f,true);
                Walk(9.35f,28,true);
                Walk(lane,28,true);
                Walk(lane,34.65f);
                Walk(-2.35f,34.65f);
                timing = false;
                long elapsed = street.WorldSeconds - departure;
                if (minutes == 12) firstTicks = ticks;
                if (street.CurrentPlace != Promenade.Place.Meeting || ticks != firstTicks ||
                    elapsed != (ticks + 5 * 60) * (24 / minutes))
                    throw new InvalidOperationException($"P2: {ticks} steps, {elapsed} seconds at {minutes} min/day");
                Debug.Log($"P2 route: {minutes} min/day, {ticks} ticks at 60 Hz, stop 5s, read 30s, pause 30s, elapsed {elapsed}s");
                Walk(lane,34.65f);
                Walk(lane,28);
                Walk(9.35f,28,true);
                Walk(9.35f,30.95f,true);
                Walk(7.05f,30.95f,true);
            }
            street.TogglePace();
            Debug.Log("PACE PASS: same route from the willow to the clock, 12 and 24 min/day");
            Walk(9.35f,30.95f,true);
            Walk(9.35f,28,true);
            Walk(lane,28,true);
            Walk(lane,start.z);
            Walk(start.x,start.z);
            if (street.CurrentPlace != Promenade.Place.Street || street.Contacts.Count != 0)
                throw new InvalidOperationException("Unexpected change on return from the bank");
            if (!street.VisitedBank || street.SunsetCount != 1)
                throw new InvalidOperationException("Lost or repeated sunset on return");
            Debug.Log("BANK PASS: direct clock route, bank, willow, horizon, walk back");
        }

        private static IEnumerator CheckShadows(StreetDemo street, Action<string> capture)
        {
            var promenade = UnityEngine.Object.FindAnyObjectByType<Promenade>();
            var sun = promenade.GetComponentInChildren<Light>();
            var material = promenade.GetComponent<MeshRenderer>().sharedMaterial;
            if (sun == null || sun.type != LightType.Directional || sun.shadows == LightShadows.None ||
                material.FindPass("ShadowCaster") < 0)
                throw new InvalidOperationException("Missing directional sun or shadow pass");

            var camera = Camera.main;
            var pose = new Pose(camera.transform.position, camera.transform.rotation);
            Vector3 before = sun.transform.forward;
            foreach (string name in new[] { "WillowSunset", "WillowNight", "WillowDay" })
            {
                street.SkipToNextLight();
                yield return null;
                yield return null;
                Vector3 direction = material.GetVector("_Sun");
                if (camera.transform.position != pose.position || camera.transform.rotation != pose.rotation ||
                    Vector3.Dot(-sun.transform.forward, direction) < .9999f ||
                    sun.enabled != (name != "WillowNight") || Vector3.Angle(before, sun.transform.forward) < 1)
                    throw new InvalidOperationException("Incorrect sun or framing at " + name);
                capture?.Invoke(name);
                before = sun.transform.forward;
            }
            street.SkipToNextLight();
            Debug.Log("SHADOW PASS: sun follows the sky, switches off at night and returns by day");
        }

        private static void CheckFrozen(StreetDemo street)
        {
            long deadline = street.WorldSeconds + 60;
            int pace = street.MinutesPerDay;
            street.AdvanceClock(30);
            street.SkipToNextLight();
            street.TogglePace();
            if (street.Walking || deadline - street.WorldSeconds != 60 || street.MinutesPerDay != pace)
                throw new InvalidOperationException("Reading or pause moved the clock or changed pace");
        }

        private static IEnumerator CheckObservation(StreetDemo street, Action<string> capture)
        {
            void Turn() => street.Walker.Move(Vector2.zero, new Vector2(180, 0), false, 0);
            Turn();
            street.SkipToNextLight();
            float until = Time.time + 1;
            while (Time.time < until) yield return null;
            if (street.SunsetId != null) throw new InvalidOperationException("Facing away counted as watching");
            capture?.Invoke("SunsetAway");
            var away = CheckWalkDialogue(street, Encounter.Walk.Daytime, "ask_sketch", "sketch", null);
            while (away.MoveNext()) yield return null;

            Turn();
            street.SetPhone(true);
            until = Time.time + 1;
            while (Time.time < until) yield return null;
            if (!street.PhoneOpen || street.SunsetId != null)
                throw new InvalidOperationException("Looking at the phone counted as watching");
            street.SetPhone(false);
            until = Time.time + 1;
            while (Time.time < until) yield return null;
            string id = street.SunsetId;
            long day = 1 + street.WorldSeconds / 86400;
            if (id != $"bank.sunset.day{day}" || street.SunsetCount != 1)
                throw new InvalidOperationException("Missing sunset while standing still: " + id);
            Turn();
            yield return null;
            Turn();
            until = Time.time + 1;
            while (Time.time < until) yield return null;
            if (street.SunsetCount != 1 || street.SunsetId != id)
                throw new InvalidOperationException("Repeated gaze duplicated the experience");
            Debug.Log($"OBSERVATION PASS: direct route, blocked view, day, facing away, phone, idle gaze, repeat, {id}");
            var topic = CheckWalkDialogue(street, Encounter.Walk.Sunset, "ask_sketch", "sketch", capture);
            while (topic.MoveNext()) yield return null;
            var shared = CheckWalkDialogue(street, Encounter.Walk.Sunset, "share_sunset", "sunset", capture);
            while (shared.MoveNext()) yield return null;
            Debug.Log($"QA-05 PASS: skipped, daytime, facing away, private, shared, replay, {id}");
        }

        private static IEnumerator CheckPace(StreetDemo street, Action<string> capture)
        {
            var root = street.GetComponent<UIDocument>().rootVisualElement;
            foreach (var (name, time) in new[] { ("SunsetBank","20:48"), ("Night","23:00"), ("Daylight","14:00") })
            {
                if (name != "SunsetBank") street.SkipToNextLight();
                yield return null;
                yield return null;
                if (!root.Q<Label>("street-time").text.EndsWith(time))
                    throw new InvalidOperationException("Incorrect street time at " + name);
                capture?.Invoke(name);
                if (name == "Night") continue;
                street.SetPhone(true);
                float until = Time.unscaledTime + .4f;
                while (Time.unscaledTime < until) yield return null;
                if (!street.PhoneOpen || root.Q<Label>(className: "phone-time").text != time)
                    throw new InvalidOperationException("Incorrect phone time at " + name);
                capture?.Invoke(name == "SunsetBank" ? "PhoneSunset" : "PhoneDaylight");
                street.SetPhone(false);
                yield return null;
            }
            street.SkipToNextLight();
        }

        public static IEnumerator WalkStreet(StreetDemo street, Action<string> capture)
        {
            var walker = street.Walker;
            const float dt = 1f / 60f;
            void Run(Vector2 direction, int frames)
            {
                for (int i = 0; i < frames; i++) walker.Move(direction, Vector2.zero, true, dt);
            }
            if (!street.Walking || street.StartConversation())
                throw new InvalidOperationException("Expected to be out of earshot at the start.");
            yield return null;
            capture?.Invoke("Street");
            Run(Vector2.up, 50);
            if (capture != null)
            {
                walker.Move(Vector2.zero, new Vector2(90,-40), false, 0);
                yield return null;
                yield return null;
                capture("PasserFeet");
                walker.Move(Vector2.zero, new Vector2(-90,40), false, 0);
            }
            Run(Vector2.up, 67);
            var stop = walker.Position;
            walker.Move(Vector2.zero, Vector2.zero, false, dt);
            if (Mathf.Abs(stop.z - 10.96f) > .08f || Mathf.Abs(stop.z - walker.Position.z) > .002f)
                throw new InvalidOperationException("Could not stop near Lada: " + walker.Position);
            yield return null;
            capture?.Invoke("NearLada");
            if (!street.CanAddress || street.Contacts.Count != 0)
                throw new InvalidOperationException("Expected an optional first greeting");
            if (capture != null)
            {
                walker.Move(Vector2.zero, new Vector2(0,-40), false, 0);
                yield return null;
                yield return null;
                capture("LadaFeet");
                walker.Move(Vector2.zero, new Vector2(0,40), false, 0);
            }
            Run(Vector2.up, 60);
            if (walker.Position.z < 11.72f || walker.Position.z > 11.95f)
                throw new InvalidOperationException("Lada collision: " + walker.Position);
            Run(Vector2.right, 75);
            if (walker.Position.x < 2.35f || walker.Position.x > 2.55f)
                throw new InvalidOperationException("Rail collision: " + walker.Position);
            walker.Move(Vector2.zero, new Vector2(62,-10), false, dt);
            yield return null;
            capture?.Invoke("River");
            walker.Move(Vector2.zero, new Vector2(118,10), false, dt);
            // Stay between the centre and riverside streams for the length of the street.
            Run(Vector2.right, 27);
            yield return null;
            capture?.Invoke("Return");
            walker.Move(Vector2.zero, new Vector2(-180,0), false, dt);
            Run(Vector2.up, 60);
            yield return null;
            if (walker.Position.z <= street.Crowd.Companion.position.z + 2f ||
                !street.Walking || street.CanAddress || street.Contacts.Count != 0)
                throw new InvalidOperationException("Walking past must leave the introduction optional");
            capture?.Invoke("WalkPast");
            Run(Vector2.up, 380);
            if (walker.Position.z < 39.15f || walker.Position.z > 39.4f)
                throw new InvalidOperationException("Far boundary: " + walker.Position);
            Run(Vector2.down, 640);
            if (walker.Position.z < -5.4f || walker.Position.z > -5.15f)
                throw new InvalidOperationException("Start boundary: " + walker.Position);
            Run(Vector2.left, 105);
            if (walker.Position.x < -4.1f || walker.Position.x > -3.85f)
                throw new InvalidOperationException("Facade collision: " + walker.Position);
            Run(Vector2.right, 45);
            Run(Vector2.up, 85);
        }

        // Run in Play Mode and in the actual Windows player. Wait through the first pass
        // without resetting the scene, then walk up to the same person on the second.
        public static IEnumerator MeetOnReturn(StreetDemo street, Action<string> capture)
        {
            const float dt = 1f / 30f;
            var camera = Camera.main;
            var player = street.Walker;
            var crowd = street.Crowd;
            var lada = crowd.Companion;
            var start = player.Position;
            if (Vector3.Distance(start, FirstPersonWalk.Spawn) > .2f)
                throw new InvalidOperationException("Expected the starting viewpoint: " + start);

            bool Visible(Transform actor)
            {
                Vector3 chest = actor.position + Vector3.up * 1.25f;
                Vector3 view = camera.WorldToViewportPoint(chest);
                return view.x > 0 && view.x < 1 && view.y > 0 && view.y < 1 && view.z > 0 &&
                    Physics.Linecast(camera.transform.position, chest, out var hit) && hit.transform == actor;
            }
            Physics.SyncTransforms();
            var initial = lada.position;
            if (!Visible(lada)) throw new InvalidOperationException("Lada obscured at spawn");
            int outgoing = 0;
            for (int i = 1; i < crowd.Count; i++)
            {
                Transform person = crowd.Person(i);
                if (person.position.z > 36 || !Visible(person)) continue;
                if (person.forward.z < .99f) throw new InvalidOperationException("Wrong flow direction");
                outgoing++;
            }
            if (outgoing < 3 || lada.forward.z > -.99f)
                throw new InvalidOperationException("Expected a single person facing the player");
            bool missed = false;
            int tick = 0;
            for (; tick < 60 * 30; tick++)
            {
                crowd.Advance(dt, start);
                float gap = Vector3.Distance(lada.position, start);
                if (gap < .67f) throw new InvalidOperationException("Lada crossed the player");
                if (tick == 60)
                {
                    if (lada.position.z >= initial.z - 2 || !Visible(lada))
                        throw new InvalidOperationException("Lada did not approach");
                    yield return null;
                    capture?.Invoke("Oncoming");
                }
                if (!missed && lada.position.z < start.z - 2)
                {
                    missed = true;
                    yield return null;
                    capture?.Invoke("Missed");
                }
                if (missed && lada.position.z > 13 && lada.position.z < 14 && Visible(lada)) break;
            }
            if (!missed || tick >= 60 * 30 || crowd.Companion != lada || player.Position != start)
                throw new InvalidOperationException("Missed the return pass");
            for (int i = 0; i < 150 && Vector3.Distance(player.Position, lada.position) > 1.55f; i++)
            {
                player.Move(Vector2.up, Vector2.zero, false, dt);
                crowd.Advance(dt, player.Position);
            }
            float distance = Vector3.Distance(player.Position, lada.position);
            if (distance > 1.55f || distance < .67f || player.Position.z < start.z + 4 || !Visible(lada))
                throw new InvalidOperationException("Could not reach Lada on return");
            yield return null;
            capture?.Invoke("SecondPass");
            Debug.Log($"CROWD PASS: {outgoing} visible, returned at {(tick+1)*dt:F1}s, approached to {distance:F2}m");
        }

        public static IEnumerator CheckGreeting(StreetDemo street, Action<string> capture)
        {
            var root = street.GetComponent<UIDocument>().rootVisualElement;
            var companion = street.Crowd.Companion;
            Vector3 where = companion.position;
            Vector3 player = street.Walker.Position;
            Vector3 eye = Camera.main.transform.position;
            Quaternion facing = Camera.main.transform.rotation;
            float rate = Time.timeScale;
            var notice = root.Q("contact-notice");
            if (street.Contacts.Count != 0 || notice.resolvedStyle.display != DisplayStyle.None)
                throw new InvalidOperationException("Walking past must not grant a contact");
            if (!street.CanAddress || root.Q("speak-prompt").resolvedStyle.display != DisplayStyle.Flex)
                throw new InvalidOperationException("Missing greeting prompt during second pass");
            street.SetPaused(true);
            yield return null;
            capture?.Invoke("Paused");
            if (!street.Paused || Time.timeScale != 0 || street.StartConversation())
                throw new InvalidOperationException("Greeting accepted while paused");
            Submit(root.Q<Button>("resume-game"));
            yield return null;
            if (!street.CanAddress || Time.timeScale != rate || companion.position != where ||
                !street.StartConversation() || street.StartConversation())
                throw new InvalidOperationException("Expected just one greeting after resume");
            yield return null;
            if (!street.InMeeting || street.StartConversation() || root.Q("greeting").resolvedStyle.display != DisplayStyle.Flex)
                throw new InvalidOperationException("Greeting not active or repeated");
            capture?.Invoke("Greeting");
            CheckFrozen(street);
            street.SetPaused(true);
            yield return null;
            street.SetPaused(false);
            yield return null;
            if (!street.InMeeting || !companion.gameObject.activeInHierarchy)
                throw new InvalidOperationException("Meeting lost after pause");
            if (root.Q<Image>("intro-portrait").image.name != "Lada" ||
                root.Q<Image>("intro-backdrop").image.name != "Promenade")
                throw new InvalidOperationException("Wrong illustration for this meeting");
            var speaker = root.Q<Label>("intro-speaker");
            var line = root.Q<Label>("intro-line");
            void Next() => Submit(root.Q<Button>("intro-next"));
            Next();
            yield return null;
            if (root.Q<Button>("ask_map") == null || speaker.text != "Дівчина з альбомом")
                throw new InvalidOperationException("Expected both questions before learning her name");
            capture?.Invoke("IntroChoice");
            CheckFrozen(street);
            Submit(root.Q<Button>("ask_detour"));
            yield return null;
            if (!line.text.Contains("п’ять вікон"))
                throw new InvalidOperationException("Unexpected answer about the detour");
            capture?.Invoke("IntroReply");
            Next();
            yield return null;
            Next();
            yield return null;
            if (speaker.text != "Лада" || !line.text.Contains("бігти"))
                throw new InvalidOperationException("Missing Lada's introduction");
            capture?.Invoke("IntroHurry");
            Next();
            yield return null;
            Next();
            yield return null;
            if (speaker.text != "Лада" || !line.text.Contains("Напишеш мені ввечері?"))
                throw new InvalidOperationException("Missing invitation to stay in touch");
            capture?.Invoke("IntroInvitation");
            Next();
            yield return null;
            if (street.Contacts.Count != 0 || notice.resolvedStyle.display != DisplayStyle.None)
                throw new InvalidOperationException("The last line is still being read");
            Submit(root.Q<Button>("leave-meeting"));
            yield return null;
            if (!street.Walking || street.Walker.Position != player || Camera.main.transform.position != eye ||
                companion.position != where || Camera.main.transform.rotation != facing || Time.timeScale != rate)
                throw new InvalidOperationException("Failed to restore the walk");
            if (street.Contacts.Count != 1 || !street.Contacts.TryGetValue(StreetCrowd.CompanionId, out var name) ||
                name != "Лада" || notice.resolvedStyle.display != DisplayStyle.Flex ||
                notice.Q<Label>(className: "contact-name").text != name || street.CanAddress)
                throw new InvalidOperationException("Expected one visible contact after returning to the city");
            capture?.Invoke("ContactAdded");
            Debug.Log("GREETING PASS: distance, pause, single greeting, resume, return");
            Debug.Log("INTRO PASS: promenade, portrait, detour, hurry, invitation");
            Debug.Log("CONTACT PASS: no early contact, one named entry, original camera restored");
        }

        // QA-03. A failed interaction only counts if Lada is still visible and within reach.
        public static IEnumerator CheckRepeatGreeting(StreetDemo street, Action<string> capture)
        {
            var root = street.GetComponent<UIDocument>().rootVisualElement;
            var companion = street.Crowd.Companion;
            var player = street.Walker.Position;
            var camera = Camera.main;
            var facing = camera.transform.rotation;

            void CheckStreet()
            {
                if (!street.Walking || street.Walker.Position != player || camera.transform.rotation != facing ||
                    street.Contacts.Count != 1 || !street.Contacts.TryGetValue(StreetCrowd.CompanionId, out var name) ||
                    name != "Лада" || root.Q("greeting").resolvedStyle.display != DisplayStyle.None ||
                    root.Q("speak-prompt").resolvedStyle.display != DisplayStyle.None)
                    throw new InvalidOperationException("Repeat changed the walk, meeting or contact");
            }

            float TryAgain()
            {
                Physics.SyncTransforms();
                var target = companion.position + Vector3.up * 1.45f;
                var point = camera.WorldToViewportPoint(target);
                float distance = Vector3.Distance(player, companion.position);
                if (distance > 3 || point.z <= 0 || point.x <= .04f || point.x >= .96f || point.y <= 0 || point.y >= 1 ||
                    !Physics.Linecast(camera.transform.position, target, out var hit) || hit.transform != companion)
                    throw new InvalidOperationException("Repeat out of reach or obstructed");
                if (street.StartConversation()) throw new InvalidOperationException("Introduction reopened");
                return distance;
            }

            // Leave the frame that closed the conversation and its input guard.
            yield return null;
            CheckStreet();
            float near = TryAgain();
            yield return null;
            CheckStreet();

            // Advance only the crowd in fixed steps until the same person passes and comes back.
            bool passed = false;
            const float dt = 1f / 30f;
            int tick = 0;
            for (; tick < 60 * 30; tick++)
            {
                street.Crowd.Advance(dt, player);
                float ahead = companion.position.z - player.z;
                if (ahead < -2f) passed = true;
                if (passed && ahead > 2f && ahead < 2.6f && companion.forward.z < 0) break;
            }
            if (tick == 60 * 30 || street.Crowd.Companion != companion)
                throw new InvalidOperationException("Acquaintance did not return");
            // The notification uses the ordinary UI clock, independent of the accelerated route.
            var notice = root.Q("contact-notice");
            float deadline = Time.unscaledTime + 6f;
            while (notice.resolvedStyle.display != DisplayStyle.None && Time.unscaledTime < deadline)
                yield return null;
            CheckStreet();
            float returned = TryAgain();
            yield return null;
            CheckStreet();
            if (notice.resolvedStyle.display != DisplayStyle.None)
                throw new InvalidOperationException("Unexpected contact notification after repeat");
            capture?.Invoke("RepeatPass");
            Debug.Log($"QA-03 PASS: repeat at {near:F2}m, next lap at {returned:F2}m, one contact, no restart");
        }

        private static void ClickPhone(Button button)
        {
            var point = button.worldBound.center;
            var hit = button.panel.Pick(point);
            if (hit != button) throw new InvalidOperationException("Cannot click " + button.name);
            var mouse = new Event { type = EventType.MouseDown, mousePosition = point, button = 0, clickCount = 1 };
            using (var down = PointerDownEvent.GetPooled(mouse))
            {
                down.target = hit;
                hit.SendEvent(down);
            }
            mouse.type = EventType.MouseUp;
            using var up = PointerUpEvent.GetPooled(mouse);
            up.target = hit;
            hit.SendEvent(up);
        }

        public static IEnumerator CheckChat(StreetDemo street, Action<string> capture)
        {
            var layer = street.GetComponent<UIDocument>().rootVisualElement.Q("phone-layer");
            var person = layer.Q<Button>("phone-contact");
            var chat = layer.Q<ScrollView>("phone-chat");
            var tip = chat.Q<Label>(className: "chat-tip");
            var back = layer.Q<Button>("phone-close");
            var font = layer.Q<Button>("phone-font");
            street.SetPhone(true);
            float until = Time.unscaledTime + .4f;
            while (Time.unscaledTime < until) yield return null;
            if (layer.Q("phone-contacts").resolvedStyle.display != DisplayStyle.Flex ||
                person.Q<Label>(className: "phone-contact-name").text != street.Contacts[StreetCrowd.CompanionId])
                throw new InvalidOperationException("Contact missing from phone");
            capture?.Invoke("Contacts");
            ClickPhone(person);
            yield return null;
            yield return null;
            var text = tip.text;
            if (chat.resolvedStyle.display != DisplayStyle.Flex || !text.Contains("лавку під вербою") ||
                !text.Contains("захід сонця") || tip.resolvedStyle.whiteSpace != WhiteSpace.Normal)
                throw new InvalidOperationException("Missing sunset recommendation");
            capture?.Invoke("Chat");
            CheckFrozen(street);
            ClickPhone(font);
            yield return null;
            yield return null;
            if (tip.resolvedStyle.fontSize != 25 || chat.verticalScroller.highValue <= 0)
                throw new InvalidOperationException("Cannot scroll large chat");
            chat.verticalScroller.value = chat.verticalScroller.highValue;
            yield return null;
            yield return null;
            capture?.Invoke("ChatLarge");
            ClickPhone(back);
            yield return null;
            yield return null;
            ClickPhone(person);
            yield return null;
            yield return null;
            if (tip.text != text || chat.resolvedStyle.display != DisplayStyle.Flex ||
                chat.Query<Label>(className: "chat-tip").ToList().Count != 1 || street.Contacts.Count != 1)
                throw new InvalidOperationException("Reopening the chat changed the recommendation");
            ClickPhone(font);
            yield return null;
            ClickPhone(back);
            yield return null;
            ClickPhone(back);
            yield return null;
            if (!street.Walking || street.PhoneOpen) throw new InvalidOperationException("Walk still suspended after chat");
            Debug.Log("QA-04 PASS: contact, tip, large print, reopen, return");
        }

        public static IEnumerator CheckPhone(StreetDemo street, Action<string> capture)
        {
            var root = street.GetComponent<UIDocument>().rootVisualElement;
            var layer = root.Q("phone-layer");
            var thread = layer.Q<ScrollView>("phone-thread");
            var message = layer.Q<Label>(className: "journal-message");
            var font = layer.Q<Button>("phone-font");
            var player = street.Walker.Position;
            var facing = Camera.main.transform.rotation;
            int contacts = street.Contacts.Count;
            street.SetPhone(true);
            float until = Time.unscaledTime + .4f;
            while (Time.unscaledTime < until) yield return null;
            if (!street.PhoneOpen || street.Walking || street.CanAddress || layer.resolvedStyle.display != DisplayStyle.Flex)
                throw new InvalidOperationException("Phone did not receive control");
            ClickPhone(layer.Q<Button>("phone-diary"));
            yield return null;
            yield return null;
            var normalSize = message.resolvedStyle.fontSize;
            capture?.Invoke("Phone");
            var photoHeight = layer.Q<Image>("journal-photo").layout.height;
            var wrap = message.resolvedStyle.whiteSpace;
            var background = layer.Q("phone-screen").resolvedStyle.backgroundColor.a;
            Debug.Log($"PHONE LAYOUT: size={normalSize}, wrap={wrap}, photo={photoHeight}, alpha={background}");
            // Pixel snapping can move each edge of the photo at a fractional panel scale.
            if (Mathf.Abs(normalSize - 18) > .5f || wrap != WhiteSpace.Normal ||
                Mathf.Abs(photoHeight - 108) > 2 || background < .99f)
                throw new InvalidOperationException("Check PHONE LAYOUT for the text, photo and background");
            ClickPhone(font);
            yield return null;
            yield return null;
            if (Mathf.Abs(message.resolvedStyle.fontSize - 25) > .5f || thread.verticalScroller.highValue <= 0)
                throw new InvalidOperationException("Expected a larger scrollable message");
            capture?.Invoke("PhoneLarge");
            thread.verticalScroller.value = thread.verticalScroller.highValue;
            yield return null;
            yield return null;
            capture?.Invoke("PhoneEnd");
            ClickPhone(layer.Q<Button>("phone-sky"));
            yield return null;
            yield return null;
            if (layer.Q<Label>(className: "journal-saved").text != "Небо над мостом")
                throw new InvalidOperationException("Phone response was not selected");
            capture?.Invoke("PhoneAnswer");
            ClickPhone(layer.Q<Button>("phone-close"));
            yield return null;
            ClickPhone(layer.Q<Button>("phone-close"));
            yield return null;
            if (!street.Walking || street.PhoneOpen || street.Walker.Position != player ||
                Camera.main.transform.rotation != facing || street.Contacts.Count != contacts)
                throw new InvalidOperationException("Phone did not return control to the same walk");
            Debug.Log($"PHONE PASS: {normalSize} to {message.resolvedStyle.fontSize}, photo, scroll, pointer reply, return");
        }

        // Exercise the actual street snapshot first. The expected case never sets any facts.
        private static IEnumerator CheckWalkDialogue(StreetDemo street, Encounter.Walk expected,
            string id, string branch, Action<string> capture)
        {
            var encounter = street.GetComponent<Encounter>();
            long time = street.WorldSeconds;
            var position = street.Walker.Position;
            string sunset = street.SunsetId;
            street.SetWalking(false);
            if (encounter.SunsetId != sunset || encounter.ToldCompanion)
                throw new InvalidOperationException("Wrong or already disclosed memory on entry: " + id);
            var choice = CheckChoice(encounter, expected, id, branch, capture);
            while (choice.MoveNext()) yield return null;
            if (encounter.SunsetId != sunset || encounter.ToldCompanion)
                throw new InvalidOperationException("Replay did not restore the private walk: " + id);
            street.SetWalking(true);
            yield return null;
            if (!street.Walking || street.WorldSeconds != time || street.Walker.Position != position ||
                street.SunsetId != sunset || street.VisitedBank != (expected != Encounter.Walk.Skipped))
                throw new InvalidOperationException("Preview changed the walk: " + id);
        }

        public static IEnumerator WalkRoutes(Encounter encounter)
        {
            var routes = new[]
            {
                (Encounter.Walk.Sunset, "share_sunset", "sunset"),
                (Encounter.Walk.Sunset, "ask_sketch", "sketch"),
                (Encounter.Walk.Skipped, "ask_sketch", "sketch"),
                (Encounter.Walk.Daytime, "mention_visit", "visit")
            };
            foreach (var (walk, id, branch) in routes)
            {
                encounter.PreviewWalk(walk);
                var choice = CheckChoice(encounter, walk, id, branch, null);
                while (choice.MoveNext()) yield return null;
            }
            encounter.PreviewWalk(Encounter.Walk.Sunset);
        }

        private static IEnumerator CheckChoice(Encounter encounter, Encounter.Walk walk, string id,
            string branch, Action<string> capture)
        {
            yield return null;
            var screen = encounter.GetComponent<UIDocument>().rootVisualElement;
            var original = screen.Q<Button>(id);
            encounter.Render();
            yield return null;
            if (original == null || screen.Q<Button>(id) != original ||
                screen.Q("bank.question") == null || screen.Q<Button>("ask_sketch") == null ||
                (screen.Q<Button>("share_sunset") != null) != (walk == Encounter.Walk.Sunset) ||
                (screen.Q<Button>("mention_visit") != null) != (walk == Encounter.Walk.Daytime) ||
                screen.Query<Button>(className: "answer").ToList().Count != (walk == Encounter.Walk.Skipped ? 1 : 2))
                throw new InvalidOperationException("Incorrect choices for " + walk);
            if (branch == "sunset") capture?.Invoke("Encounter");
            if (walk != Encounter.Walk.Sunset) capture?.Invoke(walk.ToString());
            Submit(original);
            yield return null;
            if (screen.Q(branch + ".reaction") == null)
                throw new InvalidOperationException("Missing reaction for " + id);
            Submit(screen.Q<Button>("next"));
            yield return null;
            var message = screen.Q(branch + ".message")?.Q<Label>(className: "line");
            if (message == null)
                throw new InvalidOperationException("Missing message for " + id);
            if (message.text.Contains("заходу сонця") != (id == "share_sunset") ||
                encounter.ToldCompanion != (id == "share_sunset"))
                throw new InvalidOperationException("Unexpected sunset knowledge for " + id);
            if (walk != Encounter.Walk.Skipped) capture?.Invoke(branch);
            Submit(screen.Q<Button>("restart"));
            yield return null;
            if (screen.Q("bank.question") == null || screen.Q<Button>(id) == null)
                throw new InvalidOperationException("Restart failed for " + walk);
        }

        private static void Submit(Button button)
        {
            using var evt = NavigationSubmitEvent.GetPooled();
            evt.target = button;
            button.SendEvent(evt);
        }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        // Each phase runs in a separate Windows process. Only the isolated slot survives.
        private static IEnumerator SaveProbe(Encounter encounter, string phase, string run)
        {
            encounter.UseTemporarySlot(Guid.ParseExact(run, "N"));
            var screen = encounter.GetComponent<UIDocument>().rootVisualElement;
            const string sketchPrefix = "sketch-";
            bool sketch = phase?.StartsWith(sketchPrefix, StringComparison.Ordinal) == true;
            if (sketch) phase = phase.Substring(sketchPrefix.Length);
            string branch = sketch ? "sketch" : "sunset";
            string reply = sketch ? "ask_sketch" : "share_sunset";
            if (phase == "question")
            {
                encounter.PreviewWalk(Encounter.Walk.Sunset);
                yield return null;
                screen.Q<Button>("ask_sketch").Focus();
                yield return null;
            }
            else
            {
                encounter.PreviewWalk(Encounter.Walk.Skipped);
                yield return null;
                Submit(screen.Q<Button>("load"));
                yield return null;
                yield return null;
                if (screen.Q<Label>("slot-status")?.text != "Діалог відновлено")
                    throw new InvalidOperationException("Load failed in " + phase);
            }

            switch (phase)
            {
                case "question":
                    break;
                case "reaction":
                    if (screen.Q("bank.question") == null || screen.Q<Button>("share_sunset") == null ||
                        screen.Q<Button>("ask_sketch") == null ||
                        screen.focusController.focusedElement != screen.Q<Button>("ask_sketch"))
                        throw new InvalidOperationException("Missing choices or focus after restart.");
                    Submit(screen.Q<Button>(reply));
                    yield return null;
                    if (screen.Q(branch + ".reaction") == null)
                        throw new InvalidOperationException("Missing choice result for " + reply);
                    break;
                case "message":
                    if (screen.Q(branch + ".reaction") == null || screen.Q<Button>("share_sunset") != null)
                        throw new InvalidOperationException("Unexpected position after choice.");
                    Submit(screen.Q<Button>("next"));
                    yield return null;
                    break;
                case "resume":
                    RequireMessage(screen, branch);
                    if (!encounter.LoadDialogue()) throw new InvalidOperationException("Second load failed.");
                    yield return null;
                    RequireMessage(screen, branch);
                    if (!encounter.LoadDialogue(true) || screen.Q(branch + ".reaction") == null)
                        throw new InvalidOperationException("Backup does not contain previous reaction.");
                    yield break;
                default:
                    throw new ArgumentException("Unknown save probe phase.");
            }
            if (phase == "message") RequireMessage(screen, branch);
            Submit(screen.Q<Button>("save"));
            yield return null;
            if (screen.Q<Label>("slot-status")?.text != "Діалог збережено")
                throw new InvalidOperationException("Save failed in " + phase);
        }

        private static void RequireMessage(VisualElement screen, string branch)
        {
            var line = screen.Q(branch + ".message")?.Q<Label>(className: "line");
            string keyword = branch == "sunset" ? "заходу сонця" : "кеди";
            if (line == null || !line.text.Contains(keyword) ||
                line.text.Contains("заходу сонця") != (branch == "sunset") || screen.Q<Button>("next") != null ||
                screen.Q<Button>("restart") == null || screen.Query<Label>(className: "line").ToList().Count != 1)
                throw new InvalidOperationException("Expected one final message for " + branch);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void RunIfRequested()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-sampleCheck") < 0) return;
            var encounter = UnityEngine.Object.FindAnyObjectByType<Encounter>();
            if (encounter != null)
            {
                encounter.GetComponent<StreetDemo>().ReadDevices = false;
                encounter.StartCoroutine(Verify(encounter));
            }
            else Application.Quit(2);
        }

        private static IEnumerator Verify(Encounter encounter)
        {
            bool failed = false;
            Application.logMessageReceived += (_, __, level) =>
            {
                if (level == LogType.Error || level == LogType.Exception || level == LogType.Assert)
                    failed = true;
            };
            yield return null;
            Action<string> capture = null;
            Action renderView = null;
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-sampleFrames") >= 0)
            {
                var folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../../../Artifacts"));
                bool fullHD = Array.IndexOf(Environment.GetCommandLineArgs(), "-sampleFullHD") >= 0;
                if (fullHD) folder = Path.Combine(folder, "FullHD");
                Directory.CreateDirectory(folder);
                var document = encounter.GetComponent<UIDocument>();
                var view = new RenderTexture(fullHD ? 1920 : Screen.width, fullHD ? 1080 : Screen.height, 24);
                var frame = new RenderTexture(view.width, view.height, 24);
                view.Create();
                frame.Create();
                var camera = Camera.main;
                camera.targetTexture = view;
                document.panelSettings.targetTexture = frame;
                document.rootVisualElement.style.backgroundImage = Background.FromRenderTexture(view);
                // The hidden player window may not drive a camera pass between test steps.
                renderView = () =>
                {
                    camera.Render();
                    document.rootVisualElement.MarkDirtyRepaint();
                };
                renderView();
                yield return new WaitForSecondsRealtime(2f);
                bool[] sunsetShade = null;
                capture = name =>
                {
                    if (name == "Encounter") SaveFrame(view, folder, "View");
                    SaveFrame(frame, folder, name);
                    if (name == "WillowSunset") sunsetShade = DeckShade(camera);
                    if (name == "WillowDay")
                    {
                        var dayShade = DeckShade(camera);
                        int changed = 0;
                        for (int i = 0; i < dayShade.Length; ++i)
                            if (dayShade[i] != sunsetShade[i]) ++changed;
                        if (changed < dayShade.Length / 100)
                            throw new InvalidOperationException("Shadows did not move across the deck");
                        Debug.Log($"SHADOW FRAME PASS: {changed} of {dayShade.Length} pixels changed shade");
                    }
                };
            }
            var args = Environment.GetCommandLineArgs();
            int probe = Array.IndexOf(args, "-saveProbe");
            int id = Array.IndexOf(args, "-saveRun");
            string phase = probe >= 0 && probe + 1 < args.Length ? args[probe + 1] : null;
            string run = id >= 0 && id + 1 < args.Length ? args[id + 1] : null;
            var street = encounter.GetComponent<StreetDemo>();
            IEnumerator CheckScene()
            {
                if (probe < 0)
                {
                    var walk = WalkStreet(street, capture);
                    while (walk.MoveNext()) yield return null;
                    Debug.Log("STREET PASS: stop, companion, rail, ends, facade");
                    var bank = CheckBankRoutes(street, capture);
                    while (bank.MoveNext()) yield return null;
                    var crowd = MeetOnReturn(street, capture);
                    while (crowd.MoveNext()) yield return null;
                    var greeting = CheckGreeting(street, capture);
                    while (greeting.MoveNext()) yield return null;
                    var repeat = CheckRepeatGreeting(street, capture);
                    while (repeat.MoveNext()) yield return null;
                    var chat = CheckChat(street, capture);
                    while (chat.MoveNext()) yield return null;
                    var phone = CheckPhone(street, capture);
                    while (phone.MoveNext()) yield return null;
                }
                street.SetWalking(false);
                yield return null;
                CheckFrozen(street);
                var dialogue = probe >= 0 ? SaveProbe(encounter, phase, run) : WalkRoutes(encounter);
                while (dialogue.MoveNext()) yield return null;
            }
            var suite = CheckScene();
            while (!failed)
            {
                yield return new WaitForEndOfFrame();
                try
                {
                    if (!suite.MoveNext()) break;
                    renderView?.Invoke();
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                    failed = true;
                }
            }
            Debug.Log(failed ? "SAMPLE FAILED" : probe >= 0 ? "SAVE PASS " + phase + " " + run :
                "SAMPLE PASS: sunset, sketch, skipped, daytime, replay");
            Application.Quit(failed ? 1 : 0);
        }

        // Compare the same frame with and without the caster. Palette changes alone cannot pass.
        private static bool[] DeckShade(Camera camera)
        {
            var sun = UnityEngine.Object.FindAnyObjectByType<Promenade>().GetComponentInChildren<Light>();
            var view = camera.targetTexture;
            var sample = new Texture2D(view.width, view.height / 3, TextureFormat.RGB24, false);
            var previous = RenderTexture.active;
            Color32[] ReadDeck()
            {
                camera.Render();
                RenderTexture.active = view;
                sample.ReadPixels(new Rect(0, 0, sample.width, sample.height), 0, 0, false);
                return sample.GetPixels32();
            }
            try
            {
                sun.enabled = false;
                var lit = ReadDeck();
                sun.enabled = true;
                var actual = ReadDeck();
                var mask = new bool[actual.Length];
                int count = 0;
                for (int i = 0; i < actual.Length; ++i)
                {
                    mask[i] = lit[i].r - actual[i].r > 15;
                    if (mask[i]) ++count;
                }
                if (count < mask.Length / 100 || count > mask.Length * .98f)
                    throw new InvalidOperationException($"Unexpected deck shadow coverage: {count}/{mask.Length}");
                return mask;
            }
            finally
            {
                sun.enabled = true;
                RenderTexture.active = previous;
                UnityEngine.Object.Destroy(sample);
            }
        }

        private static void SaveFrame(RenderTexture frame, string folder, string name)
        {
            var image = new Texture2D(frame.width, frame.height, TextureFormat.RGB24, false);
            var previous = RenderTexture.active;
            RenderTexture.active = frame;
            image.ReadPixels(new Rect(0,0,frame.width,frame.height),0,0);
            image.Apply();
            RenderTexture.active = previous;
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG());
            if (image.GetPixel(frame.width / 2, frame.height * 3 / 4).maxColorComponent < .05f)
                throw new InvalidOperationException("Empty frame: " + name);
            UnityEngine.Object.Destroy(image);
        }
#endif
    }
}
