using System;
using System.Collections;
using System.IO;
using Berdates.Unity;
using UnityEngine;
using UnityEngine.UIElements;

namespace Berdates.Sample
{
    // Runs only when explicitly requested for the public sample. Never touches a save slot.
    public static class SampleCheck
    {
        public static IEnumerator BothRoutes(Encounter encounter, Action<string> capture)
        {
            var screen = encounter.GetComponent<UIDocument>().rootVisualElement;
            foreach (string id in new[] { "share_sunset", "ask_sketch" })
            {
                string branch = id == "share_sunset" ? "sunset" : "sketch";
                var original = screen.Q<Button>(id);
                encounter.Render();
                yield return null;
                if (original == null || screen.Q<Button>(id) != original ||
                    screen.Q("bank.question") == null || screen.Query<Button>().ToList().Count != 2)
                    throw new InvalidOperationException("Choice lost on repaint");
                if (branch == "sunset") capture?.Invoke("Encounter");
                Submit(original);
                yield return null;
                if (screen.Q(branch + ".reaction") == null)
                    throw new InvalidOperationException("Missing reaction for " + id);
                Submit(screen.Q<Button>("next"));
                yield return null;
                if (screen.Q(branch + ".message") == null)
                    throw new InvalidOperationException("Missing message for " + id);
                capture?.Invoke(branch);
                Submit(screen.Q<Button>("restart"));
                yield return null;
            }
            if (screen.Q("bank.question") == null)
                throw new InvalidOperationException("Restart failed");
        }

        private static void Submit(Button button)
        {
            using var evt = NavigationSubmitEvent.GetPooled();
            evt.target = button;
            button.SendEvent(evt);
        }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void RunIfRequested()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-sampleCheck") < 0) return;
            var encounter = UnityEngine.Object.FindAnyObjectByType<Encounter>();
            if (encounter != null) encounter.StartCoroutine(Verify(encounter));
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
                camera.Render();
                document.panelSettings.targetTexture = frame;
                document.rootVisualElement.style.backgroundImage = Background.FromRenderTexture(view);
                yield return new WaitForSecondsRealtime(2f);
                capture = name =>
                {
                    if (name == "Encounter") SaveFrame(view, folder, "View");
                    SaveFrame(frame, folder, name);
                };
            }
            var suite = BothRoutes(encounter, capture);
            while (!failed)
            {
                yield return new WaitForEndOfFrame();
                try
                {
                    if (!suite.MoveNext()) break;
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                    failed = true;
                }
            }
            Debug.Log(failed ? "SAMPLE FAILED" : "SAMPLE PASS: sunset, sketch, replay");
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
