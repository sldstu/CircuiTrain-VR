using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace CircuiTrain.Tutorial
{
    /// <summary>
    /// One teachable item in a mission: the tool (matched to a FocusTarget by Label),
    /// Ohmar's SEE and LEARN lines, the DO objective, and the PROVE verdicts.
    /// This is the "teaching script" data type that drives the mission FSM.
    /// </summary>
    [System.Serializable]
    public class TeachingStep
    {
        public string toolLabel;
        [TextArea(2, 4)] public string seeLine;
        [TextArea(2, 4)] public string learnLine;
        public string objective;
        [TextArea(1, 3)] public string proveCorrect;
        [TextArea(1, 3)] public string proveWrong;
    }

    /// <summary>
    /// Runs a mission as a sequence of TeachingSteps through the Focus-Lock camera:
    /// for each tool  SEE (lock + name)  ->  LEARN (purpose + how)  ->  DO (player clicks
    /// the tool)  ->  PROVE (verdict), then a Combine round (identify a tool by purpose).
    /// Builds its own dialogue UI so no manual wiring is needed. Failure is free (retry).
    /// </summary>
    public class TeachingMissionRunner : MonoBehaviour
    {
        [Header("Wiring")]
        [SerializeField] private FocusRig rig;
        [SerializeField] private Transform toolsRoot;

        [Header("Content (auto-seeds Mission 1 if left empty)")]
        [SerializeField] private List<TeachingStep> steps = new List<TeachingStep>();
        [SerializeField] private string combinePrompt =
            "Now, without me naming it. I need a wire held while I read the panel. Get me the right tool.";
        [SerializeField] private string combineAnswerLabel = "Lineman's Pliers";
        [SerializeField] private string combineCorrect = "That is the one. You did not even need the name. Magaling.";
        [SerializeField] private string combineWrong = "Think about the job: grip and hold. Try again.";
        [TextArea(2,3)] [SerializeField] private string finalLine =
            "That is every tool for this job. You chose each one right. Now the real work begins.";

        [Header("Pacing")]
        [SerializeField] private float seeSeconds = 3.0f;
        [SerializeField] private float learnSeconds = 4.5f;
        [SerializeField] private float proveSeconds = 2.5f;

        private Camera cam;
        private Canvas canvas;
        private Text nameLabel;
        private Text bodyLabel;
        private Text objectiveLabel;
        private Dictionary<string, FocusTarget> byLabel = new Dictionary<string, FocusTarget>();

        private bool awaitingClick;
        private FocusTarget expected;
        private FocusTarget lastClicked;

        private void Start()
        {
            cam = (rig != null) ? rig.GetComponent<Camera>() : Camera.main;
            if (steps == null || steps.Count == 0) SeedMission1();
            IndexTargets();
            BuildUI();
            StartCoroutine(RunAll());
        }

        private void IndexTargets()
        {
            byLabel.Clear();
            if (toolsRoot == null) return;
            foreach (var t in toolsRoot.GetComponentsInChildren<FocusTarget>())
            {
                if (!byLabel.ContainsKey(t.Label)) byLabel.Add(t.Label, t);
            }
        }

        private FocusTarget Find(string label)
        {
            FocusTarget t;
            return byLabel.TryGetValue(label, out t) ? t : null;
        }

        private void Update()
        {
            if (!awaitingClick || cam == null || Mouse.current == null) return;
            if (Mouse.current.leftButton.wasPressedThisFrame)
            {
                Vector2 mp = Mouse.current.position.ReadValue();
                Ray ray = cam.ScreenPointToRay(mp);
                RaycastHit hit;
                if (Physics.Raycast(ray, out hit, 50f))
                {
                    var ft = hit.collider.GetComponentInParent<FocusTarget>();
                    if (ft != null) lastClicked = ft;
                }
            }
        }

        private IEnumerator RunAll()
        {
            yield return new WaitForSeconds(0.6f);
            for (int i = 0; i < steps.Count; i++)
            {
                yield return RunStep(steps[i]);
            }
            yield return RunCombine();
            if (rig != null) rig.Release();
            Say("Manong Ohmar", finalLine, "");
            yield return new WaitForSeconds(4f);
            CircuiTrain.Flow.GameFlow.ReturnToHub(true);
        }

        private IEnumerator RunStep(TeachingStep step)
        {
            var target = Find(step.toolLabel);
            if (target == null)
            {
                Say("(missing)", "No tool matched: " + step.toolLabel, "");
                yield return new WaitForSeconds(1.5f);
                yield break;
            }

            // SEE
            if (rig != null) rig.FocusOn(target);
            Say("Manong Ohmar", step.seeLine, "");
            yield return new WaitForSeconds(seeSeconds);

            // LEARN  (with ghost demonstration: the tool mimes its use)
            var ghost = target.GetComponentInChildren<GhostDemo>();
            if (ghost != null) ghost.Play();
            Say("Manong Ohmar", step.learnLine, "");
            yield return new WaitForSeconds(learnSeconds);
            if (ghost != null) ghost.Stop();

            // DO  (wait for the player to click the focused tool)
            expected = target;
            lastClicked = null;
            awaitingClick = true;
            Say("Manong Ohmar", step.learnLine, step.objective);
            while (true)
            {
                if (lastClicked != null)
                {
                    if (lastClicked == expected) break;
                    Say("Manong Ohmar", step.proveWrong, step.objective);
                    lastClicked = null;
                }
                yield return null;
            }
            awaitingClick = false;

            // PROVE
            Say("Manong Ohmar", step.proveCorrect, "");
            yield return new WaitForSeconds(proveSeconds);
        }

        private IEnumerator RunCombine()
        {
            var answer = Find(combineAnswerLabel);
            if (answer == null) yield break;
            if (rig != null) rig.Release();       // overview: all tools visible
            yield return new WaitForSeconds(0.8f);

            expected = answer;
            lastClicked = null;
            awaitingClick = true;
            Say("Manong Ohmar", combinePrompt, "Click the right tool for the job.");
            while (true)
            {
                if (lastClicked != null)
                {
                    if (lastClicked == expected) break;
                    Say("Manong Ohmar", combineWrong, "Click the right tool for the job.");
                    lastClicked = null;
                }
                yield return null;
            }
            awaitingClick = false;
            if (rig != null) rig.FocusOn(answer);
            Say("Manong Ohmar", combineCorrect, "");
            yield return new WaitForSeconds(proveSeconds);
        }

        /// <summary>Test hook: simulate a correct click on the current expected tool.</summary>
        public void DebugSelectExpected() { lastClicked = expected; }

        private void Say(string who, string body, string objective)
        {
            if (nameLabel != null) nameLabel.text = who;
            if (bodyLabel != null) bodyLabel.text = body;
            if (objectiveLabel != null)
            {
                objectiveLabel.text = objective;
                objectiveLabel.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(objective));
            }
        }

        private void SeedMission1()
        {
            steps = new List<TeachingStep>
            {
                new TeachingStep{
                    toolLabel = "Insulated Screwdriver",
                    seeLine = "This one, anak. The insulated screwdriver. You will reach for it more than any other tool. See the thick rubber on the shaft? That sleeve is the only thing between your hand and a live terminal.",
                    learnLine = "You use it to tighten the screws that hold a wire down. The insulation matters more than the blade. If the shaft is bare, it can bridge two terminals and make a short with your own hand.",
                    objective = "Click the insulated screwdriver.",
                    proveCorrect = "Good. Right tool, right grip.",
                    proveWrong = "Not that one. Look for the thick insulated sleeve on the shaft."
                },
                new TeachingStep{
                    toolLabel = "Voltage Tester",
                    seeLine = "Before you trust that a wire is dead, you check it. This is your voltage tester.",
                    learnLine = "You touch it to the terminal. A light or a beep means the line is live, so hands off. Nothing means it is safe to work. Do not guess, always check.",
                    objective = "Click the voltage tester.",
                    proveCorrect = "That habit will keep you safe, anak.",
                    proveWrong = "Not that one. The tester is the one with the dial and the probes."
                },
                new TeachingStep{
                    toolLabel = "Lineman's Pliers",
                    seeLine = "When you need to grip, twist, or cut a wire, you reach for these. Lineman's pliers.",
                    learnLine = "The flat jaws grip and twist the wires together, and there is a cutter inside for trimming. After the screwdriver, this is the one you will use most.",
                    objective = "Click the lineman's pliers.",
                    proveCorrect = "Tama. Strong grip, clean cut.",
                    proveWrong = "Look again. The lineman's pliers have flat jaws, not the small notches of a stripper."
                },
                new TeachingStep{
                    toolLabel = "Wire Stripper",
                    seeLine = "To bare a wire without hurting it, you use a wire stripper.",
                    learnLine = "Match the right notch to the size of the wire, and the copper comes out clean. Wrong notch and you nick the wire, a weak spot that heats up later.",
                    objective = "Click the wire stripper.",
                    proveCorrect = "Clean strip, no nicks. That is the standard.",
                    proveWrong = "That is not the stripper. The stripper has the row of small notches for the wire sizes."
                }
            };
        }

        private void BuildUI()
        {
            var go = new GameObject("TeachingHud");
            go.transform.SetParent(transform, false);
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 520;
            go.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.referenceResolution = new Vector2(1920, 1080);
            go.AddComponent<GraphicRaycaster>();

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            // Objective chip (top-center)
            var objPanel = MakePanel(canvas.transform, "ObjectivePanel",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -70),
                new Vector2(900, 64), new Color(0.05f, 0.05f, 0.07f, 0.8f));
            objectiveLabel = MakeText(objPanel.transform, "ObjectiveText", font, 30, TextAnchor.MiddleCenter,
                new Color(1f, 0.66f, 0f, 1f));
            objectiveLabel.fontStyle = FontStyle.Bold;
            objPanel.SetActive(false);

            // Dialogue panel (bottom)
            var dlg = MakePanel(canvas.transform, "DialoguePanel",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 320),
                new Vector2(1500, 210), new Color(0.05f, 0.05f, 0.07f, 0.86f));

            nameLabel = MakeText(dlg.transform, "NameText", font, 34, TextAnchor.UpperLeft,
                new Color(1f, 0.66f, 0f, 1f));
            nameLabel.fontStyle = FontStyle.Bold;
            var nrt = nameLabel.rectTransform;
            nrt.anchorMin = new Vector2(0, 1); nrt.anchorMax = new Vector2(1, 1);
            nrt.pivot = new Vector2(0, 1); nrt.offsetMin = new Vector2(40, -70);
            nrt.offsetMax = new Vector2(-40, -14);

            bodyLabel = MakeText(dlg.transform, "BodyText", font, 30, TextAnchor.UpperLeft, Color.white);
            var brt = bodyLabel.rectTransform;
            brt.anchorMin = new Vector2(0, 0); brt.anchorMax = new Vector2(1, 1);
            brt.pivot = new Vector2(0.5f, 1f); brt.offsetMin = new Vector2(40, 24);
            brt.offsetMax = new Vector2(-40, -76);
        }

        private GameObject MakePanel(Transform parent, string name, Vector2 aMin, Vector2 aMax,
            Vector2 anchoredPos, Vector2 size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            var rt = img.rectTransform;
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos; rt.sizeDelta = size;
            return go;
        }

        private Text MakeText(Transform parent, string name, Font font, int size, TextAnchor anchor, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.alignment = anchor; t.color = color;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            var rt = t.rectTransform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(16, 8); rt.offsetMax = new Vector2(-16, -8);
            return t;
        }
    }
}
