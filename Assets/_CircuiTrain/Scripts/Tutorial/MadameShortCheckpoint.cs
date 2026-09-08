using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace CircuiTrain.Tutorial
{
    /// <summary>One boss round: a job prompt and the tool that answers it.</summary>
    [System.Serializable]
    public class BossRound
    {
        public string prompt;
        public string answerLabel;   // must match a tool's FocusTarget Label
    }

    /// <summary>
    /// Madame Short: the Release-stage checkpoint that closes the Basic Tools module.
    /// A fast "grab the right tool" boss check under mild time pressure. Loud but harmless:
    /// a wrong pick or a timeout just flashes and repeats the round (failure is free). Clearing
    /// every round drops her HP to zero. Reuses the tool click-detection; builds its own boss HUD.
    /// This is the reusable boss pattern every later boss can copy.
    /// </summary>
    public class MadameShortCheckpoint : MonoBehaviour
    {
        [Header("Wiring")]
        [SerializeField] private Camera cam;
        [SerializeField] private Transform toolsRoot;

        [Header("Boss")]
        [SerializeField] private string bossName = "MADAME SHORT";
        [SerializeField] private List<BossRound> rounds = new List<BossRound>();
        [SerializeField] private float roundSeconds = 6f;

        [Header("Lines (simple English, rare Tagalog word)")]
        [TextArea(2, 4)] [SerializeField] private string introOhmar =
            "Careful, anak. This is Madame Short. She is loud, but she cannot hurt you. Just grab the right tool, fast.";
        [TextArea(2, 4)] [SerializeField] private string introBoss =
            "HA! You think you know your tools? Prove it. Move fast, or we short out together!";
        [SerializeField] private string hitLine = "Tama! That is the right tool.";
        [SerializeField] private string missLine = "Wrong! Try again. Steady, but quick.";
        [SerializeField] private string timeoutLine = "Too slow! Do it again.";
        [TextArea(2, 4)] [SerializeField] private string winBoss = "HMP! So you do know your tools... for now.";
        [TextArea(2, 4)] [SerializeField] private string winOhmar =
            "There, anak. You passed. Basic Tools is done. You are ready for the next one.";

        private Dictionary<string, FocusTarget> byLabel = new Dictionary<string, FocusTarget>();
        private Canvas canvas;
        private Text bossLabel, promptLabel, subtitleLabel;
        private Image[] hpSegments;
        private Image timerFill;
        private Image flash;

        private bool awaitingClick;
        private FocusTarget expected;
        private FocusTarget lastClicked;
        private int hp;

        private void Start()
        {
            if (cam == null) cam = Camera.main;
            if (rounds == null || rounds.Count == 0) SeedRounds();
            IndexTargets();
            BuildUI();
            StartCoroutine(RunBoss());
        }

        private void IndexTargets()
        {
            byLabel.Clear();
            if (toolsRoot == null) return;
            foreach (var t in toolsRoot.GetComponentsInChildren<FocusTarget>())
                if (!byLabel.ContainsKey(t.Label)) byLabel.Add(t.Label, t);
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
                Ray ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());
                RaycastHit hit;
                if (Physics.Raycast(ray, out hit, 50f))
                {
                    var ft = hit.collider.GetComponentInParent<FocusTarget>();
                    if (ft != null) lastClicked = ft;
                }
            }
        }

        private IEnumerator RunBoss()
        {
            hp = rounds.Count;
            RefreshHp();
            Boss(introOhmar, "Manong Ohmar");
            yield return new WaitForSeconds(3.5f);
            Boss(introBoss, bossName);
            yield return new WaitForSeconds(3f);

            for (int i = 0; i < rounds.Count; i++)
            {
                yield return RunRound(rounds[i]);
                hp--;
                RefreshHp();
                Boss(hitLine, "Manong Ohmar");
                yield return new WaitForSeconds(1.4f);
            }

            if (timerFill != null) timerFill.fillAmount = 0f;
            promptLabel.text = "";
            Boss(winBoss, bossName);
            yield return new WaitForSeconds(3f);
            Boss(winOhmar, "Manong Ohmar");
            yield return new WaitForSeconds(4f);
            CircuiTrain.Flow.GameFlow.ReturnToHub(true);
        }

        private IEnumerator RunRound(BossRound round)
        {
            expected = Find(round.answerLabel);
            promptLabel.text = round.prompt;
            while (true)
            {
                lastClicked = null;
                awaitingClick = true;
                float t = roundSeconds;
                bool answered = false;
                while (t > 0f)
                {
                    if (timerFill != null) timerFill.fillAmount = Mathf.Clamp01(t / roundSeconds);
                    if (lastClicked != null)
                    {
                        if (lastClicked == expected) { answered = true; break; }
                        awaitingClick = false;
                        yield return Flash(missLine);
                        lastClicked = null;
                        awaitingClick = true;
                    }
                    t -= Time.deltaTime;
                    yield return null;
                }
                awaitingClick = false;
                if (answered) { if (timerFill != null) timerFill.fillAmount = 1f; yield break; }
                yield return Flash(timeoutLine);   // timed out: repeat the round
            }
        }

        private IEnumerator Flash(string line)
        {
            Boss(line, bossName);
            if (flash == null) yield break;
            float d = 0.35f;
            for (float e = 0f; e < d; e += Time.deltaTime)
            {
                float a = Mathf.PingPong(e / d * 2f, 1f) * 0.5f;
                flash.color = new Color(0.9f, 0.1f, 0.1f, a);
                yield return null;
            }
            flash.color = new Color(0.9f, 0.1f, 0.1f, 0f);
        }

        private void Boss(string line, string who)
        {
            if (subtitleLabel != null) subtitleLabel.text = "<b>" + who + ":</b>  " + line;
        }

        private void RefreshHp()
        {
            if (hpSegments == null) return;
            for (int i = 0; i < hpSegments.Length; i++)
                if (hpSegments[i] != null)
                    hpSegments[i].color = (i < hp) ? new Color(0.85f, 0.15f, 0.20f, 1f)
                                                   : new Color(0.25f, 0.10f, 0.12f, 1f);
        }

        private void SeedRounds()
        {
            rounds = new List<BossRound>
            {
                new BossRound{ prompt = "Quick! The wire might still be live. Grab the tool that checks it.", answerLabel = "Voltage Tester" },
                new BossRound{ prompt = "I need to twist two wires together. Which tool?", answerLabel = "Lineman's Pliers" },
                new BossRound{ prompt = "Tighten this terminal screw, now!", answerLabel = "Insulated Screwdriver" },
                new BossRound{ prompt = "Bare the end of this wire. Grab the right tool.", answerLabel = "Wire Stripper" }
            };
        }

        // ---------- UI ----------
        private void BuildUI()
        {
            var go = new GameObject("BossHud");
            go.transform.SetParent(transform, false);
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 540;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            go.AddComponent<GraphicRaycaster>();

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            // full-screen damage flash (harmless)
            var fl = MakePanel(canvas.transform, "Flash", new Vector2(0,0), new Vector2(1,1), Vector2.zero, Vector2.zero, new Color(0.9f,0.1f,0.1f,0f));
            var flrt = fl.GetComponent<RectTransform>(); flrt.offsetMin = Vector2.zero; flrt.offsetMax = Vector2.zero;
            flash = fl.GetComponent<Image>(); flash.raycastTarget = false;

            // boss banner (top)
            var banner = MakePanel(canvas.transform, "BossBanner", new Vector2(0.5f,1f), new Vector2(0.5f,1f), new Vector2(0,-64), new Vector2(1200,96), new Color(0.10f,0.02f,0.03f,0.9f));
            bossLabel = MakeText(banner.transform, "BossName", font, 40, TextAnchor.MiddleCenter, new Color(0.95f,0.25f,0.28f,1f));
            bossLabel.fontStyle = FontStyle.Bold; bossLabel.text = bossName;
            var brt = bossLabel.rectTransform; brt.offsetMin = new Vector2(20,44); brt.offsetMax = new Vector2(-20,-8);

            // HP segments row under the name
            int n = Mathf.Max(1, rounds.Count);
            hpSegments = new Image[n];
            float segW = 1100f / n;
            for (int i = 0; i < n; i++)
            {
                var seg = MakePanel(banner.transform, "HP"+i, new Vector2(0.5f,0f), new Vector2(0.5f,0f),
                    new Vector2((i - (n-1)/2f)*segW, 22), new Vector2(segW-8, 16), Color.red);
                hpSegments[i] = seg.GetComponent<Image>();
            }

            // prompt (center-top)
            var promptPanel = MakePanel(canvas.transform, "PromptPanel", new Vector2(0.5f,1f), new Vector2(0.5f,1f), new Vector2(0,-190), new Vector2(1400,90), new Color(0.05f,0.05f,0.07f,0.8f));
            promptLabel = MakeText(promptPanel.transform, "Prompt", font, 34, TextAnchor.MiddleCenter, Color.white);
            promptLabel.fontStyle = FontStyle.Bold;

            // timer bar (thin, under prompt)
            var timerBg = MakePanel(canvas.transform, "TimerBg", new Vector2(0.5f,1f), new Vector2(0.5f,1f), new Vector2(0,-250), new Vector2(1000,14), new Color(0f,0f,0f,0.6f));
            var fillGO = MakePanel(timerBg.transform, "TimerFill", new Vector2(0,0), new Vector2(1,1), Vector2.zero, Vector2.zero, new Color(0.95f,0.8f,0.2f,1f));
            var frt = fillGO.GetComponent<RectTransform>(); frt.offsetMin = Vector2.zero; frt.offsetMax = Vector2.zero;
            timerFill = fillGO.GetComponent<Image>();
            timerFill.type = Image.Type.Filled; timerFill.fillMethod = Image.FillMethod.Horizontal;
            timerFill.fillOrigin = (int)Image.OriginHorizontal.Left; timerFill.fillAmount = 1f;

            // subtitle (bottom)
            var sub = MakePanel(canvas.transform, "SubtitlePanel", new Vector2(0.5f,0f), new Vector2(0.5f,0f), new Vector2(0,110), new Vector2(1500,150), new Color(0.05f,0.05f,0.07f,0.86f));
            subtitleLabel = MakeText(sub.transform, "Subtitle", font, 30, TextAnchor.MiddleLeft, Color.white);
            subtitleLabel.supportRichText = true;
            var srt = subtitleLabel.rectTransform; srt.offsetMin = new Vector2(40,16); srt.offsetMax = new Vector2(-40,-16);
        }

        private GameObject MakePanel(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            var rt = img.rectTransform;
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = new Vector2(0.5f,0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            return go;
        }

        private Text MakeText(Transform parent, string name, Font font, int size, TextAnchor anchor, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.alignment = anchor; t.color = color;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var rt = t.rectTransform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(12,6); rt.offsetMax = new Vector2(-12,-6);
            return t;
        }
    }
}
