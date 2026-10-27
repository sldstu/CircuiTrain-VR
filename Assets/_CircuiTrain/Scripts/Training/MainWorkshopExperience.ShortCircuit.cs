using CircuiTrain.UI.Style;
using UnityEngine;
using UnityEngine.UI;

namespace CircuiTrain.Training
{
    public sealed partial class MainWorkshopExperience
    {
        MainShortCircuitCinematic cinematic;
        MadameShortPerformance bossPerformance,portraitPerformance;
        RectTransform playerStatus,portraitPanel;
        Image playerHealth;
        Text playerLabel,playerValue,bossValue;
        MadameShortEffects bossEffects,portraitEffects;
        RawImage portraitTraces;
        Image portraitGlow,portraitRing;
        float portraitFlash;
        Camera portraitCamera;
        RenderTexture portraitTexture;
        GameObject portraitModel;
        int lastShortMistakes=-1,lastShortMilestones=-1;
        public bool CinematicActive => cinematic!=null && cinematic.Active;
        public MainShortCircuitCinematic ShortCinematic => cinematic;
        public MadameShortPerformance BossPerformance => bossPerformance;
        public bool BossPortraitVisible => portraitPanel!=null && portraitPanel.gameObject.activeInHierarchy;
        public float PlayerHealth => session.IsShortCircuitMission ? session.ShortState.PlayerHealth01:1;

        void BuildShortPresentation()
        {
            cinematic=gameObject.AddComponent<MainShortCircuitCinematic>();
            cinematic.Initialize(practice,roomCamera,focusRig,operationCamera,madameShort?.transform);
            if(madameShort!=null) { bossPerformance=madameShort.AddComponent<MadameShortPerformance>(); bossPerformance.Initialize(madameShort); }
            playerStatus=Rect("Player safety reserve",missionSafeArea);
            playerStatus.anchorMin=playerStatus.anchorMax=new Vector2(0,1); playerStatus.pivot=new Vector2(0,1);
            playerStatus.anchoredPosition=new Vector2(28,-24); playerStatus.sizeDelta=new Vector2(390,82);
            StatusPanel(playerStatus,GameUi.Accent,false,out playerLabel,out playerValue,out playerHealth);
            playerStatus.gameObject.SetActive(false);
            // The boss bar sits left of the pause button; her live portrait hangs under it.
            bossStatus.anchoredPosition=new Vector2(-104,-24); bossStatus.sizeDelta=new Vector2(390,82);
            portraitPanel=Rect("Miniature Madame Short",missionSafeArea);
            portraitPanel.anchorMin=portraitPanel.anchorMax=new Vector2(1,1); portraitPanel.pivot=new Vector2(1,1);
            portraitPanel.anchoredPosition=new Vector2(-104,-116); portraitPanel.sizeDelta=new Vector2(196,214);
            BuildPortraitBackdrop();
            var live=Rect("Live portrait",portraitPanel); live.anchorMin=Vector2.zero; live.anchorMax=Vector2.one; live.offsetMin=new Vector2(4,4); live.offsetMax=new Vector2(-4,-4);
            var raw=live.gameObject.AddComponent<RawImage>(); raw.raycastTarget=false;
            var frame=GameUi.Image(portraitPanel,"Frame",GameUi.Skin.panelBorder,GameUi.Purple); GameUi.Stretch(frame.rectTransform);
            var tick=GameUi.Image(portraitPanel,"Corner accent",GameUi.Skin.panelCornerAccent,GameUi.PurpleBright,false);
            GameUi.Place(tick.rectTransform,Vector2.one,Vector2.one,Vector2.zero,new Vector2(23,23));
            if(madameShortPrefab!=null) {
                portraitModel=Instantiate(madameShortPrefab,transform); portraitModel.name="Madame Short portrait actor";
                portraitModel.transform.position=new Vector3(9000,-9000,9000); portraitModel.transform.rotation=Quaternion.Euler(0,180,0);
                foreach(var item in portraitModel.GetComponentsInChildren<Transform>(true)) item.gameObject.layer=31;
                var renderers=portraitModel.GetComponentsInChildren<Renderer>(); var bounds=renderers[0].bounds;
                foreach(var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                var capture=new GameObject("Miniature character camera"); capture.transform.SetParent(transform,false);
                portraitCamera=capture.AddComponent<Camera>(); portraitCamera.clearFlags=CameraClearFlags.SolidColor;
                // Clear to transparent: the animated violet backdrop shows through around her.
                portraitCamera.backgroundColor=new Color(0,0,0,0); portraitCamera.cullingMask=1<<31;
                portraitCamera.nearClipPlane=.01f; portraitCamera.farClipPlane=10; portraitCamera.fieldOfView=35;
                portraitCamera.transform.position=bounds.center+new Vector3(0,.08f,-bounds.size.y*1.95f);
                portraitCamera.transform.LookAt(bounds.center+Vector3.up*.05f);
                portraitTexture=new RenderTexture(256,288,16,RenderTextureFormat.ARGB32) {name="Madame Short live portrait"}; portraitTexture.Create();
                portraitCamera.targetTexture=portraitTexture; raw.texture=portraitTexture;
                portraitPerformance=portraitModel.AddComponent<MadameShortPerformance>(); portraitPerformance.Audible=false; portraitPerformance.Initialize(portraitModel);
                roomCamera.cullingMask&=~(1<<31);
            }
            portraitPanel.gameObject.SetActive(false); if(portraitCamera!=null) portraitCamera.enabled=false;
        }
        void SyncShortPresentation()
        {
            bool boss=session.IsShortCircuitMission;
            bool presentationPaused=session.Paused && session.Stage!=TrainingStage.Result;
            caption.gameObject.SetActive(!boss);
            playerStatus.gameObject.SetActive(boss); portraitPanel.gameObject.SetActive(boss);
            if(portraitCamera!=null) portraitCamera.enabled=boss && !presentationPaused;
            if(portraitModel!=null) portraitModel.SetActive(boss);
            if(!boss) { lastShortMistakes=lastShortMilestones=-1; }
            bossPerformance?.SetPaused(presentationPaused); portraitPerformance?.SetPaused(presentationPaused);
            if(boss && session.Stage==TrainingStage.Ready && !cinematic.Active) {
                lastShortMistakes=lastShortMilestones=-1;
                bossPerformance?.SetHealth(1); portraitPerformance?.SetHealth(1);
                bossPerformance?.SetPresentation(BossReaction.Idle); portraitPerformance?.SetPresentation(BossReaction.Idle);
            }
            if(session.Stage==TrainingStage.ShortCircuitTeaching && !cinematic.Active)
                cinematic.StartDemonstration(()=>Command(session.ShortDemonstrationCompleted));
            else if(session.Stage!=TrainingStage.ShortCircuitTeaching && cinematic.Active && !cinematic.Entrance) cinematic.Stop();
        }
        void UpdateShortPresentation()
        {
            if(cinematic.Active) { speaker.text=cinematic.Entrance ? "MADAME SHORT":"MANONG OHMAR · WATCH THE CONNECTION"; Say(cinematic.Caption); }
            if(!session.IsShortCircuitMission) return;
            var state=session.ShortState;
            playerLabel.text="YOUR HP · "+Mathf.RoundToInt(state.PlayerHealth01*100);
            playerHealth.rectTransform.anchorMax=new Vector2(state.PlayerHealth01,1);
            bossLabel.text="MADAME SHORT · "+Mathf.RoundToInt(state.BossHealth01*100)+" HP";
            bossHealth.rectTransform.anchorMax=new Vector2(state.BossHealth01,1);
            bossPerformance?.SetHealth(state.BossHealth01); portraitPerformance?.SetHealth(state.BossHealth01);
            if(lastShortMistakes>=0 && state.Mistakes>lastShortMistakes) React(BossReaction.Laugh);
            else if(lastShortMilestones>=0 && state.CompletedMilestones>lastShortMilestones) React(state.Complete ? BossReaction.Defeat:BossReaction.Hurt);
            lastShortMistakes=state.Mistakes; lastShortMilestones=state.CompletedMilestones;
        }
        /// <summary>The voice of the boss in this fight.</summary>
        string BossVoice => IsRevvy ? VoiceCast.Revvy : IsFloater ? VoiceCast.Floater : IsOverload ? VoiceCast.Overload : IsArchibald ? VoiceCast.Archibald : VoiceCast.Madame;
        /// <summary>The fight starts: the boss says hello (heard only).</summary>
        void BossArrived() => VoiceOver.Taunt(BossVoice,VoiceCast.Entrance(BossVoice,session.MissionId==BoardAssessment.RevengeMissionId),.4f);
        void React(BossReaction reaction)
        {
            // A mistake: the boss laughs, then taunts (heard only: nothing shows in a boss fight).
            if(reaction==BossReaction.Laugh) VoiceOver.Taunt(BossVoice,VoiceCast.Mistake(BossVoice),1.4f);
            if(IsRevvy) { ReactRevvy(reaction); return; }
            if(IsFloater) { ReactFloater(reaction); return; }
            if(IsOverload) { ReactOverload(reaction); return; }
            if(IsArchibald) { ReactArchibald(reaction); return; }
            bossPerformance?.SetPresentation(reaction,true); portraitPerformance?.SetPresentation(reaction,true);
            // Her electricity answers: a laugh crackles, a hit throws sparks.
            if(reaction==BossReaction.Laugh) { bossEffects?.Crackle(1.5f); portraitEffects?.Crackle(1.5f); }
            else if(reaction==BossReaction.Hurt) { bossEffects?.Burst(.7f); portraitEffects?.Burst(.6f); }
        }
        /// <summary>A navy status panel with an icon tile, a label, a big number and a bar.</summary>
        void StatusPanel(RectTransform panel,Color tone,bool boss,out Text label,out Text value,out Image fill)
        {
            Plate(panel,GameUi.WithAlpha(GameUi.PanelColor,.95f),boss ? GameUi.WithAlpha(GameUi.Purple,.8f):(Color?)null);
            panel.GetComponent<Image>().raycastTarget=false;
            var tile=GameUi.Image(panel,"Icon tile",GameUi.Skin.squareFill,GameUi.WithAlpha(tone,.18f));
            GameUi.Place(tile.rectTransform,new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(12,0),new Vector2(56,56));
            if(GameUi.Skin.squareBorder!=null) { var line=GameUi.Image(tile.rectTransform,"Border",GameUi.Skin.squareBorder,tone); GameUi.Stretch(line.rectTransform); }
            var icon=GameUi.Icon(tile.rectTransform,"Bolt",GameUi.Skin.iconBolt,tone,30);
            GameUi.Place(icon.rectTransform,new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero,new Vector2(30,30));
            label=GameUi.Label(panel,"Label","",17,GameUi.Text,FontStyle.Bold,TextAnchor.UpperLeft);
            GameUi.TopLeft(label.rectTransform,80,12,200,24);
            value=GameUi.Label(panel,"Value","",30,tone,FontStyle.Bold,TextAnchor.UpperRight);
            GameUi.TopLeft(value.rectTransform,250,6,124,40);
            var bar=GameUi.Bar(panel,"Bar",tone,14);
            GameUi.TopLeft(bar.Rect,80,52,294,14);
            fill=bar.Fill;
        }
        /// <summary>Her portrait's backdrop: drifting circuit traces, a violet glow that flares with her sparks, a turning ring.</summary>
        void BuildPortraitBackdrop()
        {
            var skin=GameUi.Skin;
            var ground=GameUi.Image(portraitPanel,"Ground",skin.panelFill,GameUi.Hex(0x170B26)); GameUi.Stretch(ground.rectTransform);
            if(skin.backdropTraces!=null) {
                var traces=GameUi.Rect("Traces",portraitPanel); GameUi.Stretch(traces,4);
                portraitTraces=traces.gameObject.AddComponent<RawImage>(); portraitTraces.texture=skin.backdropTraces;
                portraitTraces.color=GameUi.WithAlpha(GameUi.PurpleBright,.35f); portraitTraces.raycastTarget=false; portraitTraces.uvRect=new Rect(0,0,.9f,1f);
            }
            portraitGlow=GameUi.Image(portraitPanel,"Glow",skin.glow,GameUi.WithAlpha(GameUi.Purple,.6f),false); portraitGlow.preserveAspect=false;
            GameUi.Place(portraitGlow.rectTransform,new Vector2(.5f,.45f),new Vector2(.5f,.5f),Vector2.zero,new Vector2(260,260));
            portraitRing=GameUi.Image(portraitPanel,"Ring",skin.circleRing,GameUi.WithAlpha(GameUi.PurpleBright,.35f),false);
            GameUi.Place(portraitRing.rectTransform,new Vector2(.5f,.45f),new Vector2(.5f,.5f),Vector2.zero,new Vector2(170,170));
        }
        void AnimatePortraitBackdrop()
        {
            if(portraitGlow==null) return;
            float t=Time.unscaledTime;
            portraitFlash=Mathf.MoveTowards(portraitFlash,0,Time.unscaledDeltaTime*2.5f);
            if(portraitTraces!=null) portraitTraces.uvRect=new Rect(Mathf.Repeat(t*.03f,1f),Mathf.Repeat(t*.015f,1f),.9f,1f);
            float pulse=.5f+.5f*Mathf.Sin(t*2.6f);
            portraitGlow.color=GameUi.WithAlpha(Color.Lerp(GameUi.Purple,Color.white,portraitFlash*.5f),.45f+.25f*pulse+.4f*portraitFlash);
            portraitGlow.rectTransform.localScale=Vector3.one*(1f+.08f*pulse+.25f*portraitFlash);
            portraitRing.rectTransform.localRotation=Quaternion.Euler(0,0,-t*40f);
            portraitRing.color=GameUi.WithAlpha(GameUi.PurpleBright,.25f+.5f*portraitFlash);
        }
        void StartShortBoss()
        {
            if(cinematic.Active) return;
            if(session.Stage==TrainingStage.Result) session.SelectMission(ShortCircuitAssessment.MissionId);
            if(session.NeedsRefresher) { StartRefresher(); return; }
            lastShortMistakes=lastShortMilestones=-1;
            React(BossReaction.Entrance);
            cinematic.StartEntrance(()=>Command(session.Begin)); diagramPanel.gameObject.SetActive(false); dirty=true;
        }
        void DisposeShortPresentation()
        {
            if(portraitTexture!=null) { portraitTexture.Release(); Destroy(portraitTexture); }
        }
    }
}
