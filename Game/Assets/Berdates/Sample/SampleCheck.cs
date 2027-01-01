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
        public static IEnumerator WalkStreet(StreetDemo street, Action<string> capture)
        {
            var walker = street.Walker;
            const float dt = 1f / 60f;
            void Run(Vector2 direction, int frames)
            {
                for (int i = 0; i < frames; i++) walker.Move(direction, Vector2.zero, true, dt);
            }
            if (!street.Walking) throw new InvalidOperationException("Expected street on start.");
            yield return null;
            capture?.Invoke("Street");
            Run(Vector2.up, 117);
            var stop = walker.Position;
            walker.Move(Vector2.zero, Vector2.zero, false, dt);
            if (Mathf.Abs(stop.z - 10.96f) > .08f || Mathf.Abs(stop.z - walker.Position.z) > .002f)
                throw new InvalidOperationException("Could not stop near Lada: " + walker.Position);
            yield return null;
            capture?.Invoke("NearLada");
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
            Run(Vector2.right, 16);
            yield return null;
            capture?.Invoke("Return");
            walker.Move(Vector2.zero, new Vector2(-180,0), false, dt);
            Run(Vector2.up, 440);
            if (walker.Position.z < 39.15f || walker.Position.z > 39.4f)
                throw new InvalidOperationException("Far boundary: " + walker.Position);
            Run(Vector2.down, 640);
            if (walker.Position.z < -5.4f || walker.Position.z > -5.15f)
                throw new InvalidOperationException("Start boundary: " + walker.Position);
            Run(Vector2.left, 105);
            if (walker.Position.x < -4.1f || walker.Position.x > -3.85f)
                throw new InvalidOperationException("Facade collision: " + walker.Position);
        }

        public static IEnumerator WalkRoutes(Encounter encounter, Action<string> capture)
        {
            var screen = encounter.GetComponent<UIDocument>().rootVisualElement;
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
                yield return null;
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
                if (message.text.Contains("заходу сонця") != (id == "share_sunset"))
                    throw new InvalidOperationException("Unexpected sunset knowledge for " + id);
                if (walk != Encounter.Walk.Skipped) capture?.Invoke(branch);
                Submit(screen.Q<Button>("restart"));
                yield return null;
                if (screen.Q("bank.question") == null || screen.Q<Button>(id) == null)
                    throw new InvalidOperationException("Restart failed for " + walk);
            }
            encounter.PreviewWalk(Encounter.Walk.Sunset);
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
                Directory.CreateDirectory(folder);
                var document = encounter.GetComponent<UIDocument>();
                var view = new RenderTexture(1280, 720, 24);
                var frame = new RenderTexture(1280, 720, 24);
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
                capture = name =>
                {
                    if (name == "Encounter") SaveFrame(view, folder, "View");
                    SaveFrame(frame, folder, name);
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
                }
                street.SetWalking(false);
                yield return null;
                var dialogue = probe >= 0 ? SaveProbe(encounter, phase, run) : WalkRoutes(encounter, capture);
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
