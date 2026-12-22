using System.Collections.Generic;
using HGW.Challenge;
using HGW.Tactical;
using HGW.UI;
using UnityEngine;
using UnityEngine.EventSystems;

namespace HGW.ChallengeUI
{
    public sealed partial class IslandExploration : MonoBehaviour
    {
        [SerializeField] GameObject worldRoot;
        [SerializeField] Camera mapCamera;
        [SerializeField] Transform grailMap;
        [SerializeField] TextAsset gridData;
        [SerializeField] float moveSpeed = 3.5f;
        [SerializeField] float panSpeed = 6f;
        [SerializeField] Vector2 zoomRange = new Vector2(2.8f, 7.35f);
        sealed class Encounter
        {
            public MapEventState item;
            public Transform model;
            public MeshRenderer[] meshes;
            public Transform blades;
            public Bounds Bounds
            {
                get
                {
                    var bounds=meshes[0].bounds;
                    for (int i=1;i<meshes.Length;i++) bounds.Encapsulate(meshes[i].bounds);
                    return bounds;
                }
            }
        }

        readonly Dictionary<int, Encounter> encounters = new Dictionary<int, Encounter>();
        ChallengeRunState run = new ChallengeRunState();
        readonly List<int> route = new List<int>();
        ExplorationGrid grid;
        IReadOnlyList<IslandCampaign.Encounter> islandBattles;
        Transform player, actors;
        LineRenderer hover, destination, trail;
        Material lines;
        Canvas feedback;
        UnityEngine.UI.Text prompt, interactionLabel;
        RectTransform notice, interaction;
        CanvasGroup interactionFade;
        int promptedTarget=-1;
        Font font;
        int current, focus = -1, hovered = -1;
        float progress, messageUntil;
        bool fighting, follow = true;
        Vector3 center, dragStart, dragOrigin;
        bool dragging;
        Color ambient;
        static readonly Color Gold = new Color(1,.72f,.14f);
        static readonly Color Cyan = new Color(.06f,.92f,.94f);
        static readonly Color Red = new Color(.94f,.16f,.12f);

        void Start()
        {
            grid = JsonUtility.FromJson<ExplorationGrid>(gridData.text);
            ambient = RenderSettings.ambientLight;
            actors = new GameObject("Exploration").transform;
            actors.SetParent(worldRoot.transform, false);
            lines = new Material(Shader.Find("Sprites/Default"));
            current = grid.spawn;
            LoadExpedition();
            player = Piece("Player", current, "Pilgrim", 1.02f, Gold);
            center = player.position;
            center.y = 0;
            initialZoom = mapCamera.orthographicSize;
            mapCamera.farClipPlane = 60;
            hover = Outline(actors, Cyan, .55f);
            destination = Outline(actors, Gold, .49f);
            trail = NewLine(actors, Gold, .042f);
            hover.enabled = destination.enabled = false;
            Place("SummoningAltar", MapEventType.Church, "召唤初始英灵", "Altar", -12f, 4.33013f);
            islandBattles = IslandLevelBook.Load(grid);
            foreach (var group in islandBattles)
                Place(group.Id,MapEventType.Combat,group.Title,"CrossedSwords",cell:group.Cell,group:group);
            Place("Intel_1", MapEventType.Intel, "骑士密卷", "Codex");
            Place("Intel_2", MapEventType.Intel, "骑士密卷", "Codex", -2, -6.062f);
            Place("Intel_3", MapEventType.Intel, "骑士密卷", "Codex", 8, 7.794f);
            Place("Boss", MapEventType.Boss, "王座上的亚瑟", "Crown");
            if(run.Scrolls>=2 && !run.MordredRecruited)
                Place("Mordred",MapEventType.MordredChallenge,"骑士的不忠","Thorn");
            CreateFeedback();
            BuildMenus();
            BuildObjective();
            BuildMapPrompts();
            EnterRegion(grid.cells[current].stage);
            PositionCamera();
            BeginSaving();
#if UNITY_EDITOR
            var draft = UnityEditor.SessionState.GetString(TrialKey, "");
            if (draft.Length > 0)
            {
                UnityEditor.SessionState.EraseString(TrialKey);
                var level = JsonUtility.FromJson<IslandLevel>(draft);
                if (level.CheckBoard() != null) return;
                run.ServantSummoned = true;
                run.Kit.Councillor = UnityEditor.SessionState.GetBool(TrialKey + ".Council",true);
                run.Kit.PrepareTrial(level.stage);
                run.DragonTeeth = 2;
                fighting = true;
                RenderSettings.ambientLight = new Color32(116,137,158,255);
                gameObject.AddComponent<TacticalBattleDemo>().Initialize(feedback,mapCamera,worldRoot,run,
                    level.CreateEvent(),(won,reason) => UnityEditor.EditorApplication.ExitPlaymode());
            }
#endif
        }

#if UNITY_EDITOR
        public const string TrialKey = "HGW.IslandEditor.Trial";
#endif

        void OnDestroy()
        {
            if (fighting) RenderSettings.ambientLight = ambient;
            if (lines) Destroy(lines);
            if (font) Destroy(font);
            if (swordFinish) Destroy(swordFinish);
        }

        Material swordFinish;

        // Keep the plinth planted. The two solid blades pivot together at their crossing.
        Transform AssembleSwords(Transform root, MeshRenderer[] meshes)
        {
            if (!swordFinish)
            {
                swordFinish=new Material(Resources.Load<Shader>("Chess/Porcelain"));
                swordFinish.SetColor("_Light",Color.white);
                swordFinish.SetColor("_Shade",new Color(.52f,.52f,.54f));
                swordFinish.SetFloat("_Width",.95f);
            }
            var pivot=new GameObject("Blades").transform;
            pivot.SetParent(root,false);
            pivot.localPosition=root.Find("Dawn").localPosition;
            foreach(var r in meshes)
            {
                if (r.name!="Seal") r.transform.SetParent(pivot,true);
                r.sharedMaterial=swordFinish;
            }
            return pivot;
        }

        void Place(string name, MapEventType type, string title, string art,
            float x = float.NaN, float z = 0, int cell = -1, IslandCampaign.Encounter group = null)
        {
            if (completed.Contains(name)) return;
            int index = cell >= 0 ? cell : grid.Nearest(float.IsNaN(x) ?
                grailMap.Find("30_Events/Socket_" + name).position : new Vector3(x,0,z));
            if (type == MapEventType.Church) altarIndex = index;
            bool hostile = Hostile(type);
            Transform model;
            if (type==MapEventType.Combat)
            {
                model=Instantiate(Resources.Load<GameObject>("IslandPieces/"+art),actors).transform;
                model.name=name;
                model.position=grid.cells[index].Top;
            }
            else model=Piece(name, index, art, type == MapEventType.Boss ? 1.23f :
                type == MapEventType.Church ? 1.14f : hostile ? .94f : .54f, hostile ? Red : Cyan);
            var meshes=model.GetComponentsInChildren<MeshRenderer>();
            encounters.Add(index, new Encounter {
                item = new MapEventState(name, type, title, "", Vector2.zero,group), model = model,
                meshes = meshes, blades=type==MapEventType.Combat ? AssembleSwords(model,meshes) : null
            });
        }

        static bool Hostile(MapEventType type) => type == MapEventType.Combat ||
            type == MapEventType.MordredChallenge || type == MapEventType.Boss;

        LineRenderer NewLine(Transform parent, Color color, float width)
        {
            var line = new GameObject("Path").AddComponent<LineRenderer>();
            line.transform.SetParent(parent, false);
            line.sharedMaterial = lines;
            line.positionCount = 0;
            line.startColor = line.endColor = color;
            line.startWidth = line.endWidth = width;
            line.numCornerVertices = 3;
            line.useWorldSpace = false;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return line;
        }

        LineRenderer Outline(Transform parent, Color color, float radius)
        {
            var line = NewLine(parent, color, .048f);
            line.loop = true;
            line.positionCount = 6;
            for (int i = 0; i < 6; i++)
            {
                float a = Mathf.PI * (i + .5f) / 3;
                line.SetPosition(i, new Vector3(radius*Mathf.Cos(a), .035f, radius*Mathf.Sin(a)));
            }
            return line;
        }

        Transform Piece(string id, int index, string art, float height, Color color)
        {
            var piece = new GameObject(id).transform;
            piece.SetParent(actors, false);
            piece.position = grid.cells[index].Top;
            Outline(piece, color, .37f);
            var body = Instantiate(Resources.Load<GameObject>("IslandPieces/" + art), piece);
            body.transform.localRotation = Quaternion.Euler(0, id == "Player" ? 155 : 197, 0);
            var mesh = body.GetComponentInChildren<MeshRenderer>();
            body.transform.localScale *= height / mesh.bounds.size.y;
            return piece;
        }

        float initialZoom;
        readonly OrbitView mapView = new OrbitView(43,32);

        void PositionCamera()
        {
            center.x = Mathf.Clamp(center.x, -15.5f, 12);
            center.z = Mathf.Clamp(center.z, -11.26f, 13);
            var cam = mapCamera.transform;
            cam.rotation = mapView.Rotation;
            cam.position = center - cam.forward * 19;
            var pose=cam.rotation * Quaternion.Euler(-12,0,0);
            foreach(var pair in encounters)
            {
                var blades=pair.Value.blades;
                if (!blades) continue;
                blades.rotation=pose;
                float rise=.025f*Mathf.Sin(Time.time*2.1f+pair.Key);
                blades.localPosition=Vector3.up*(.644f+rise);
            }
        }

        void CameraInput()
        {
            mapView.Read(false);
            if (Input.GetKeyDown(KeyCode.R)) mapCamera.orthographicSize = initialZoom;
            var axes = Quaternion.Euler(0,mapView.Yaw,0);
            var offset = axes * new Vector3(Input.GetAxisRaw("Horizontal"), 0, Input.GetAxisRaw("Vertical"));
            if (offset.sqrMagnitude > 0)
            {
                follow = false;
                center += offset.normalized * (panSpeed * Time.deltaTime);
            }
            mapCamera.orthographicSize = Mathf.Clamp(mapCamera.orthographicSize -
                Input.mouseScrollDelta.y * .48f, zoomRange.x, zoomRange.y);
            if (Input.GetMouseButtonDown(2) && !EventSystem.current.IsPointerOverGameObject())
            {
                dragging = true;
                follow = false;
                dragStart = Input.mousePosition;
                dragOrigin = center;
            }
            dragging &= Input.GetMouseButton(2) && !mapView.Dragging;
            if (dragging)
            {
                var d = (dragStart - Input.mousePosition) * (2 * mapCamera.orthographicSize / Mathf.Max(1,Screen.height));
                center = dragOrigin + axes * new Vector3(d.x,0,d.y / Mathf.Max(.5f,mapCamera.transform.up.y));
            }
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.R)) follow = true;
            if (follow) center = Vector3.Lerp(center, new Vector3(player.position.x,0,player.position.z),
                1 - Mathf.Exp(-9 * Time.deltaTime));
            PositionCamera();
        }

        internal bool UsesEscape => fighting
            ? TryGetComponent<TacticalBattleDemo>(out var combat) && combat.UsesEscape
            : page!=0 && pendingHex==0;

        void Update()
        {
            if (fighting || DemoMenu.Blocked) return;
            if (MenuInput()) return;
            Step(Time.deltaTime);
            CameraInput();
            bool overUI=EventSystem.current.IsPointerOverGameObject();
            var ray = mapCamera.ScreenPointToRay(Input.mousePosition);
            hovered = -1;
            float nearest = float.PositiveInfinity;
            foreach (var pair in encounters)
            {
                foreach(var mesh in pair.Value.meshes)
                {
                    // Reject distant meshes before transforming the ray into model space.
                    if (!mesh.bounds.IntersectRay(ray)) continue;
                    // Raycast in model space so rotating the swords does not enlarge their hit area.
                    var inv=mesh.transform.worldToLocalMatrix;
                    var local=new Ray(inv.MultiplyPoint3x4(ray.origin),inv.MultiplyVector(ray.direction));
                    if (!mesh.localBounds.IntersectRay(local,out float hit)) continue;
                    float dist=Vector3.Dot(mesh.transform.TransformPoint(local.GetPoint(hit))-ray.origin,ray.direction);
                    if (dist>=nearest) continue;
                    hovered = pair.Key;
                    nearest = dist;
                }
            }
            if (hovered < 0) hovered = grid.Pick(ray);
            if(overUI) hovered=-1;
            hover.enabled = !mapView.Dragging && !dragging && hovered >= 0;
            if (hover.enabled)
            {
                hover.transform.position = grid.cells[hovered].Top;
                hover.startColor = hover.endColor = Accessible(hovered) ? Cyan : CardSurface.Rose;
            }
            if (Input.GetMouseButtonDown(0) && hover.enabled) MoveTo(hovered);
            if (route.Count>0) { HideMapPrompts(); return; }
            int target=Nearby();
            if (Input.GetKeyDown(KeyCode.E) && target>=0) { Interact(target); return; }
            UpdateMapPrompts(target);
        }

        int Nearby()
        {
            if (InReach(hovered)) return hovered;
            if (InReach(focus)) return focus;
            foreach (var index in encounters.Keys) if (InReach(index)) return index;
            return -1;
        }

        bool InReach(int index) => encounters.ContainsKey(index) && Accessible(index) &&
            (index == current || (grid.Adjacent(current,index) &&
            Vector3.Distance(grid.cells[index].Top, grid.cells[current].Top) < 1.6f));

        public void MoveTo(int goal)
        {
            if (fighting || goal < 0 || goal >= grid.cells.Length) return;
            if (!Accessible(goal))
            {
                Notify(frontier==0 ? "请先在教堂祭坛召唤英灵" :
                    $"桥梁未开放  ·  {IslandCampaign.Names[frontier]}还剩 {Remaining(frontier)} 组敌人");
                return;
            }
            focus = goal;
            messageUntil = 0;
            // A new click can redirect an ongoing walk after its current edge.
            var start = route.Count > 0 ? route[0] : current;
            var path = grid.Route(start,goal,encounters.ContainsKey,frontier);
            if (encounters.ContainsKey(goal) && path.Count > 0 &&
                Vector3.Distance(grid.cells[goal].Top,grid.cells[path.Count > 1 ? path[path.Count-2] : start].Top)<1.6f)
                path.RemoveAt(path.Count-1);
            route.Clear();
            if (start != current) route.Add(start);
            route.AddRange(path);
            destination.enabled = route.Count > 0;
            destination.transform.position = grid.cells[goal].Top;
            follow = true;
            DrawRoute();
        }

        void DrawRoute()
        {
            trail.positionCount = route.Count == 0 ? 0 : route.Count+1;
            if (route.Count == 0) return;
            trail.SetPosition(0,player.position + Vector3.up*.07f);
            for (int i=0;i<route.Count;i++) trail.SetPosition(i+1, grid.cells[route[i]].Top + Vector3.up*.07f);
        }

        void Step(float dt)
        {
            if (route.Count == 0) return;
            var a = grid.cells[current].Top;
            var b = grid.cells[route[0]].Top;
            var span = Vector3.Distance(a,b);
            progress = Mathf.Min(1, progress + dt * moveSpeed / span);
            var p = Vector3.Lerp(a,b,progress);
            var heading = Quaternion.LookRotation(new Vector3(b.x-a.x,0,b.z-a.z), Vector3.up);
            var model = player.GetChild(1);
            model.rotation = Quaternion.RotateTowards(model.rotation, heading, dt*720);
            var flat = new Vector2(b.x-a.x,b.z-a.z).magnitude;
            if (flat >= 1.1f)
                p.y = Mathf.Lerp(a.y, b.y, Mathf.InverseLerp(.415f, flat-.415f, progress*flat)) + .024f;
            else
                p.y += 4*progress*(1-progress)*(.075f + Mathf.Abs(a.y-b.y)*.6f);
            if (progress >= 1) p = b;
            player.position = p;
            trail.SetPosition(0,p+Vector3.up*.07f);
            if (progress < 1) return;
            current = route[0];
            Checkpoint();
            DemoMenu.Sound(move:true);
            EnterRegion(grid.cells[current].stage);
            route.RemoveAt(0);
            progress = 0;
            destination.enabled = route.Count > 0;
            DrawRoute();
        }

        void CreateFeedback()
        {
            if (EventSystem.current == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            feedback = new GameObject("Interaction",typeof(RectTransform),typeof(Canvas)).GetComponent<Canvas>();
            feedback.transform.SetParent(transform,false);
            feedback.renderMode = RenderMode.ScreenSpaceOverlay;
            font = Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","SimHei","Arial"},32);
        }

        void BuildMapPrompts()
        {
            interaction=Box(shortcuts,"InteractionPrompt",0,0,310,54);
            interaction.anchorMin=interaction.anchorMax=interaction.pivot=new Vector2(.5f,0);
            interactionFade=interaction.gameObject.AddComponent<CanvasGroup>();
            interactionFade.blocksRaycasts=false;
            IvoryRelief.Mount(interaction,IvoryRelief.Cut.Badge,IvoryRelief.Ivory,IvoryRelief.Bronze,3);
            GuideGraphic.Key(interaction,font,"E",30,15,37);
            interactionLabel=Label(interaction,"",72,0,214,54,19,Ink,true);
            interactionLabel.fontStyle=FontStyle.Bold;
            interactionLabel.resizeTextForBestFit=true;
            interactionLabel.resizeTextMinSize=15;
            interactionLabel.resizeTextMaxSize=19;
            notice=Box(shortcuts,"FieldNotice",0,0,494,46);
            notice.anchorMin=notice.anchorMax=notice.pivot=new Vector2(.5f,0);
            IvoryRelief.Mount(notice,IvoryRelief.Cut.Badge,IvoryRelief.Ivory,IvoryRelief.Bronze,2);
            prompt=Label(notice,"",24,0,446,46,18,IvoryRelief.Blue,true);
            prompt.resizeTextForBestFit=true;
            prompt.resizeTextMaxSize=18;
            prompt.resizeTextMinSize=14;
            HideMapPrompts();
        }

        void HideMapPrompts()
        {
            promptedTarget=-1;
            if(interaction.gameObject.activeSelf) interaction.gameObject.SetActive(false);
            if(notice.gameObject.activeSelf) notice.gameObject.SetActive(false);
        }

        void UpdateMapPrompts(int target)
        {
            if(titleGroup.gameObject.activeSelf) { HideMapPrompts(); return; }
            if(target!=promptedTarget)
            {
                promptedTarget=target;
                interaction.gameObject.SetActive(target>=0);
                interactionFade.alpha=0;
                if(target>=0)
                {
                    var item=encounters[target].item;
                    interactionLabel.text=Hostile(item.Type) ? "开始战斗  ·  "+item.Title :
                        target==altarIndex ? run.ServantSummoned ? "查看契约英灵" : "召唤初始英灵" :
                        "拾取  ·  "+item.Title;
                }
            }
            if(target>=0 && interactionFade.alpha<1)
            {
                interactionFade.alpha=Mathf.MoveTowards(interactionFade.alpha,1,Time.unscaledDeltaTime*6);
                interaction.anchoredPosition=Vector2.up*Mathf.SmoothStep(20,36,interactionFade.alpha);
            }
            bool showing=Time.time<messageUntil;
            if(notice.gameObject.activeSelf!=showing) notice.gameObject.SetActive(showing);
            if(showing) notice.anchoredPosition=Vector2.up*(target>=0 ? 105 : 40);
        }

        void Notify(string text)
        {
            RefreshSupplies();
            messageUntil=Time.time+2.4f;
            prompt.text=text;
        }

        public void Interact(int index)
        {
            if (page != 0 || fighting || route.Count != 0 || !InReach(index)) return;
            var target = encounters[index];
            var item = target.item;
            if (item.Type == MapEventType.Church) { OpenPage(2); return; }
            if (Hostile(item.Type))
            {
                if (!run.ServantSummoned) { Notify("请先在教堂祭坛召唤英灵"); return; }
                StartCoroutine(EnterBattle(index,item));
                return;
            }
            Remove(index);
            if (item.Type == MapEventType.Intel)
            {
                run.Scrolls++;
                run.ManaGearBonus += 5;
                Notify("魔力上限 +5  ·  密卷 " + run.Scrolls + " / 3");
                if (run.Scrolls == 2)
                {
                    Place("Mordred", MapEventType.MordredChallenge, "骑士的不忠", "Thorn");
                    Notify("密卷已拼合  ·  莫德雷德出现");
                }
                RefreshObjective();
                Checkpoint();
            }

        }


        System.Collections.IEnumerator EnterBattle(int index, MapEventState item)
        {
            Checkpoint();
            fighting = true;
            dragging = false;
            hover.enabled=false;
            HideMapPrompts();
            titleGroup.gameObject.SetActive(false);
            objectiveGroup.alpha=1;
            objectiveGroup.blocksRaycasts=true;
            shortcuts.gameObject.SetActive(false);
            // Independent overlay survives deactivation of the exploration canvas.
            var curtain = new GameObject("DuelCurtain",typeof(RectTransform),typeof(Canvas),
                typeof(UnityEngine.UI.CanvasScaler),typeof(UnityEngine.UI.GraphicRaycaster));
            curtain.transform.SetParent(transform,false);
            var canvas = curtain.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 120;
            var scaler = curtain.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600,900);
            scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.Expand;
            var blocker = Plate(curtain.transform,0,0,0,0,Color.clear);
            Stretch(blocker.rectTransform);
            blocker.raycastTarget = true;
            var left = Plate(curtain.transform,0,0,0,0,Ink).rectTransform;
            var right = Plate(curtain.transform,0,0,0,0,Ink).rectTransform;
            Stretch(left);
            Stretch(right);
            foreach (var curtainHalf in new[]{left,right})
            {
                var mist=Box(curtainHalf,"CloudBank",0,0,0,0).gameObject.AddComponent<UnityEngine.UI.RawImage>();
                Stretch(mist.rectTransform);
                mist.raycastTarget=false;
                mist.texture=Resources.Load<Texture2D>("TideCourt/CloudBank");
            }
            var emblem = Box(curtain.transform,"Seal",0,0,600,300);
            emblem.anchorMin = emblem.anchorMax = emblem.pivot = Vector2.one*.5f;
            var fade = emblem.gameObject.AddComponent<CanvasGroup>();
            var dial = Box(emblem,"Dial",0,0,0,0);
            dial.anchorMin = dial.anchorMax = dial.pivot = Vector2.one*.5f;
            for (int i=0;i<48;i++)
            {
                float a = i*Mathf.PI/24;
                var tick = Plate(dial,0,0,i%6==0 ? 5 : 2,i%6==0 ? 32 : 10,i%6==0 ? Brass : Slate);
                tick.rectTransform.pivot = Vector2.one*.5f;
                tick.rectTransform.anchoredPosition = new Vector2(Mathf.Sin(a),Mathf.Cos(a))*187;
                tick.rectTransform.localRotation = Quaternion.Euler(0,0,-i*7.5f);
            }
            CardSurface.Depth(Plate(emblem,0,81,600,138,Ink).rectTransform,IvoryRelief.Bronze);
            IvoryRelief.Piece(emblem,0,76,150,88);
            IvoryRelief.Piece(emblem,1,524,150,88);
            Label(emblem,"战   斗   开   始",0,93,600,32,21,Brass,true);
            Label(emblem,item.Title,0,124,600,79,48,Pearl,true).fontStyle = FontStyle.Bold;
            var battle = GetComponent<TacticalBattleDemo>() ?? gameObject.AddComponent<TacticalBattleDemo>();
            for (int phase=0;phase<2;phase++)
            {
                float duration = phase==0 ? .32f : .38f;
                for (float t=0;t<1;t+=Time.deltaTime/duration)
                {
                    float amount = Mathf.SmoothStep(0,1,phase==0 ? t : 1-t);
                    left.anchorMax = new Vector2(.501f*amount,1);
                    right.anchorMin = new Vector2(1-.501f*amount,0);
                    fade.alpha = Mathf.InverseLerp(.45f,1,amount);
                    emblem.localScale = Vector3.one*Mathf.Lerp(.75f,1,amount);
                    dial.localRotation = Quaternion.Euler(0,0,(phase+t)*45);
                    yield return null;
                }
                if (phase!=0) continue;
                left.anchorMax = new Vector2(.501f,1);
                right.anchorMin = new Vector2(.499f,0);
                fade.alpha = 1;
                emblem.localScale = Vector3.one;
                yield return null;
                RenderSettings.ambientLight = new Color32(116,137,158,255);
                int teethBeforeBattle=run.DragonTeeth;
                battle.Initialize(feedback,mapCamera,worldRoot,run,item,(won,reason) =>
                {
                    fighting = false;
                    closedFrame = Time.frameCount;
                    shortcuts.gameObject.SetActive(true);
                    RenderSettings.ambientLight = ambient;
                    if (!won)
                    {
                        bool refund=run.DragonTeeth<teethBeforeBattle;
                        run.DragonTeeth=teethBeforeBattle;
                        Notify((reason=="RoundLimit" ? "回合耗尽" : "已撤退")+(refund ? "，已返还龙牙" : "，可再次挑战"));
                        if(SaveFailed) Checkpoint();
                        return;
                    }
                    SettleVictory(index,item);
                    RefreshObjective();
                    if(pendingHex!=0) OpenPage(4);
                },()=>SettleVictory(index,item));
                battle.enabled = false;
                yield return new WaitForSeconds(.34f);
            }
            Destroy(curtain);
            battle.enabled = true;
        }

        // The bridge has a debrief. Commit before the player can quit from it.
        // The normal return callback may run later, so use removal as the once-only guard.
        void SettleVictory(int index, MapEventState item)
        {
            if(!encounters.ContainsKey(index)) return;
            Remove(index);
            if(item.Type==MapEventType.Boss) { run.BossDefeated=true; Notify("亚瑟王已击败"); }
            else if(item.Type==MapEventType.MordredChallenge)
            { run.MordredRecruited=true; Notify("莫德雷德已加入"); }
            else { run.DragonTeeth++; Notify(run.Kit.Award() ? "龙牙 +1  ·  获得龙鳞护符" : "战斗胜利  ·  龙牙 +1"); }
            int stage=grid.cells[index].stage;
            if(Remaining(stage)==0 && run.Kit.Hex.CanClaim(stage))
            {
                pendingHex=stage;
                hexLoot=prompt.text;
            }
            WriteCheckpoint();
        }

        void Remove(int index)
        {
            completed.Add(encounters[index].item.Id);
            Destroy(encounters[index].model.gameObject);
            encounters.Remove(index);
        }
    }
}
