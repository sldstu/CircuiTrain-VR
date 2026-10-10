using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace CircuiTrain.Training
{
    /// <summary>Magnified live copies of the real tool/wire over a softly blurred room snapshot.
    /// The room camera stays put. Pointer coordinates are mapped back to the same work plane.
    /// No colliders, inputs, assessment state or automatic tool motion exist in the copies.</summary>
    public sealed class MainStrippingFocus : MonoBehaviour
    {
        const int DetailLayer=31; // Unassigned in this project's TagManager; isolated from the room camera.
        const float Scale=2.8f;
        static readonly Vector3 Stage=new Vector3(1000,0,1000);
        sealed class Copy { public Renderer Source; public MeshRenderer Renderer; }
        readonly Dictionary<Renderer,Copy> copies=new Dictionary<Renderer,Copy>();
        readonly List<Renderer> sources=new List<Renderer>();
        readonly List<Renderer> snapshotHidden=new List<Renderer>();
        readonly List<bool> snapshotHiddenStates=new List<bool>();
        Transform toolRoot,wireRoot,sleeveRoot;
        Camera roomCamera,detailCamera;
        Canvas canvas;
        RawImage backdrop,foreground;
        RenderTexture sceneTexture,blurTemp,blurred,detailTexture;
        Material blur;
        Vector3 workOrigin;
        int savedMask,width,height;
        bool snapshotPending;
        public bool Active { get; private set; }
        public float Magnification => Scale;
        public bool BackgroundBlurred => Active && blurred!=null && !snapshotPending;
        public Camera DetailCamera => detailCamera;

        public void Initialize(Camera camera) { roomCamera=camera; }
        void Build()
        {
            if(canvas!=null) return;
            var root=new GameObject("Stripping work focus"); root.transform.SetParent(transform,false);
            canvas=root.AddComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceOverlay; canvas.sortingOrder=550;
            backdrop=Image(root.transform,"Soft workshop background"); backdrop.color=new Color(.65f,.68f,.72f,1);
            foreground=Image(root.transform,"Magnified live stripper and wire");
            var cameraObject=new GameObject("Stripping detail render camera"); cameraObject.transform.SetParent(root.transform,false);
            detailCamera=cameraObject.AddComponent<Camera>(); detailCamera.enabled=false;
            detailCamera.orthographic=true; detailCamera.orthographicSize=.38f;
            detailCamera.clearFlags=CameraClearFlags.SolidColor; detailCamera.backgroundColor=Color.clear;
            detailCamera.cullingMask=1<<DetailLayer; detailCamera.nearClipPlane=.01f; detailCamera.farClipPlane=3;
            detailCamera.allowHDR=false; detailCamera.allowMSAA=false;
            var data=detailCamera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing=false; data.renderShadows=false; data.requiresColorOption=CameraOverrideOption.Off;
            data.requiresDepthOption=CameraOverrideOption.Off;
            var keyObject=new GameObject("Detail work light"); keyObject.transform.SetParent(root.transform,false);
            var key=keyObject.AddComponent<Light>(); key.type=LightType.Directional;
            key.cullingMask=1<<DetailLayer; key.shadows=LightShadows.None; key.intensity=1.5f;
            key.color=new Color(1,.94f,.84f); key.transform.rotation=Quaternion.Euler(45,-35,0);
            blur=new Material(Resources.Load<Shader>("WorkshopPresentation/BackgroundBlur"));
            root.SetActive(false);
        }
        static RawImage Image(Transform parent,string name)
        {
            var obj=new GameObject(name,typeof(RectTransform)); obj.transform.SetParent(parent,false);
            var rect=(RectTransform)obj.transform; rect.anchorMin=Vector2.zero; rect.anchorMax=Vector2.one;
            rect.offsetMin=rect.offsetMax=Vector2.zero;
            var image=obj.AddComponent<RawImage>(); image.raycastTarget=false; return image;
        }
        static RenderTexture Texture(int w,int h,int depth,string name)
        {
            var texture=new RenderTexture(w,h,depth,RenderTextureFormat.ARGB32) {name=name,filterMode=FilterMode.Bilinear};
            texture.Create(); return texture;
        }
        void Resize()
        {
            width=Screen.width; height=Screen.height;
            DisposeTextures();
            int h=Mathf.Min(height,900),w=Mathf.RoundToInt(h*(float)width/height);
            sceneTexture=Texture(Mathf.Max(1,w/3),Mathf.Max(1,h/3),24,"Stripping room snapshot");
            blurTemp=Texture(sceneTexture.width,sceneTexture.height,0,"Stripping horizontal blur");
            blurred=Texture(sceneTexture.width,sceneTexture.height,0,"Stripping soft background");
            detailTexture=Texture(w,h,24,"Live stripping foreground");
            backdrop.texture=blurred; foreground.texture=detailTexture;
            detailCamera.aspect=(float)width/height; snapshotPending=true;
        }
        public void Show(Vector3 origin,Transform tool,Transform wire,Transform sleeve,WorkshopOperationGuidance guidance)
        {
            Build(); workOrigin=origin;
            if(!Active) {
                Active=true; savedMask=roomCamera.cullingMask; roomCamera.cullingMask&=~(1<<DetailLayer);
                canvas.gameObject.SetActive(true); snapshotPending=true;
            }
            if(width!=Screen.width || height!=Screen.height || detailTexture==null) Resize();
            if(toolRoot!=tool || wireRoot!=wire || sleeveRoot!=sleeve) {
                sources.Clear(); toolRoot=tool; wireRoot=wire; sleeveRoot=sleeve;
                foreach(var root in new[]{tool,wire,sleeve}) sources.AddRange(root.GetComponentsInChildren<MeshRenderer>(true));
            }
            foreach(var copy in copies.Values) copy.Renderer.enabled=false;
            foreach(var source in sources) SyncCopy(source);
            foreach(var source in guidance.VisibleRenderers) SyncCopy(source);
            var rotation=Quaternion.Euler(72,0,0);
            // Frame the jaws, exposed copper and full pull distance. The intact wire tail can
            // continue behind the lower cue; neither the cut band nor destination does.
            var focus=Stage+new Vector3(-.080f,.015f,.060f)*Scale;
            var offset=rotation*new Vector3(-.04f*2*.38f*detailCamera.aspect,.06f*2*.38f,1);
            detailCamera.transform.SetPositionAndRotation(focus-offset,rotation);
            if(snapshotPending) {
                // Capture the room without a second, blurry copy of this same tool and wire.
                // Restore every original visibility flag immediately after the one-off render.
                snapshotHidden.Clear(); snapshotHiddenStates.Clear(); snapshotHidden.AddRange(sources);
                foreach(var renderer in guidance.VisibleRenderers) snapshotHidden.Add(renderer);
                foreach(var renderer in snapshotHidden) { snapshotHiddenStates.Add(renderer.forceRenderingOff); renderer.forceRenderingOff=true; }
                try { RenderPipeline.SubmitRenderRequest(roomCamera,new UniversalRenderPipeline.SingleCameraRequest {destination=sceneTexture}); }
                finally { for(int i=0;i<snapshotHidden.Count;i++) snapshotHidden[i].forceRenderingOff=snapshotHiddenStates[i]; }
                blur.SetVector("_Direction",Vector2.right); Graphics.Blit(sceneTexture,blurTemp,blur);
                blur.SetVector("_Direction",Vector2.up); Graphics.Blit(blurTemp,blurred,blur);
                snapshotPending=false;
            }
            RenderPipeline.SubmitRenderRequest(detailCamera,new UniversalRenderPipeline.SingleCameraRequest {destination=detailTexture});
        }
        void SyncCopy(Renderer source)
        {
            if(source==null || !source.enabled || !source.gameObject.activeInHierarchy) return;
            var filter=source.GetComponent<MeshFilter>(); if(filter==null || filter.sharedMesh==null) return;
            if(!copies.TryGetValue(source,out var copy)) {
                var obj=new GameObject("Focus copy: "+source.name); obj.transform.SetParent(canvas.transform,false); obj.layer=DetailLayer;
                obj.AddComponent<MeshFilter>().sharedMesh=filter.sharedMesh;
                var renderer=obj.AddComponent<MeshRenderer>(); renderer.sharedMaterials=source.sharedMaterials;
                renderer.shadowCastingMode=ShadowCastingMode.Off; renderer.receiveShadows=false;
                copy=new Copy {Source=source,Renderer=renderer}; copies.Add(source,copy);
            }
            var target=copy.Renderer.transform;
            target.SetPositionAndRotation(Stage+(source.transform.position-workOrigin)*Scale,source.transform.rotation);
            target.localScale=source.transform.lossyScale*Scale; copy.Renderer.enabled=true;
        }
        public Vector3 WorldToScreenPoint(Vector3 world)
        {
            var point=detailCamera.WorldToViewportPoint(Stage+(world-workOrigin)*Scale);
            return new Vector3(point.x*Screen.width,point.y*Screen.height,point.z);
        }
        public Vector3 ScreenToWorkPoint(Vector2 screen)
        {
            var ray=detailCamera.ViewportPointToRay(new Vector3(screen.x/Screen.width,screen.y/Screen.height,0));
            return new Plane(Vector3.up,Stage).Raycast(ray,out float distance) ? workOrigin+(ray.GetPoint(distance)-Stage)/Scale:workOrigin;
        }
        public void Hide()
        {
            if(!Active) return;
            Active=false; roomCamera.cullingMask=savedMask; canvas.gameObject.SetActive(false);
        }
        void DisposeTextures()
        {
            foreach(var texture in new[]{sceneTexture,blurTemp,blurred,detailTexture}) if(texture!=null) { texture.Release(); Destroy(texture); }
        }
        void OnDisable() { Hide(); }
        void OnDestroy() { Hide(); DisposeTextures(); if(blur!=null) Destroy(blur); }
    }
}
