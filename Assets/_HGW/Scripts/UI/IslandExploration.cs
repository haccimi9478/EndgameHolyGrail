using System.Collections.Generic;
using HGW.Challenge;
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
            public MeshRenderer mesh;
        }

        readonly Dictionary<int, Encounter> encounters = new Dictionary<int, Encounter>();
        readonly ChallengeRunState run = new ChallengeRunState { ServantSummoned = true };
        readonly List<int> route = new List<int>();
        ExplorationGrid grid;
        Transform player, actors;
        LineRenderer hover, destination, trail;
        Material lines;
        Canvas feedback;
        UnityEngine.UI.Text prompt;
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
            player = Piece("Player", current, "Pilgrim", 1.02f, Gold);
            center = player.position;
            center.y = 0;
            mapCamera.farClipPlane = 60;
            hover = Outline(actors, Cyan, .55f);
            destination = Outline(actors, Gold, .49f);
            trail = NewLine(actors, Gold, .042f);
            hover.enabled = destination.enabled = false;
            Place("Combat_1", MapEventType.Combat, "赤甲守卫", "Warden");
            Place("Combat_2", MapEventType.Combat, "暮色术士", "Oracle");
            Place("Combat_5", MapEventType.Combat, "赤甲守卫", "Warden");
            Place("Combat_3", MapEventType.Combat, "暮色术士", "Oracle", -13, -9.526f);
            Place("Combat_4", MapEventType.Combat, "赤甲守卫", "Warden", 6f, -6.062f);
            Place("East", MapEventType.Combat, "暮色术士", "Oracle", 5, .866f);
            Place("North", MapEventType.Combat, "赤甲守卫", "Warden", -.5f, 10.392f);
            Place("Intel_1", MapEventType.Intel, "骑士密卷", "Codex");
            Place("Intel_2", MapEventType.Intel, "骑士密卷", "Codex", -2, -6.062f);
            Place("Intel_3", MapEventType.Intel, "骑士密卷", "Codex", 8, 7.794f);
            Place("Boss", MapEventType.Boss, "王座上的亚瑟", "Crown");
            CreateFeedback();
            BuildMenus();
            BuildCombatPrompt();
            EnterRegion(grid.cells[current].stage);
            PositionCamera();
        }

        void OnDestroy()
        {
            if (fighting) RenderSettings.ambientLight = ambient;
            if (lines) Destroy(lines);
            if (font) Destroy(font);
        }

        void Place(string name, MapEventType type, string title, string art,
            float x = float.NaN, float z = 0)
        {
            var p = float.IsNaN(x) ? grailMap.Find("30_Events/Socket_" + name).position : new Vector3(x,0,z);
            int index = grid.Nearest(p);
            bool hostile = Hostile(type);
            var model = Piece(name, index, art, type == MapEventType.Boss ? 1.23f :
                hostile ? .94f : .54f, hostile ? Red : Cyan);
            encounters.Add(index, new Encounter {
                item = new MapEventState(name, type, title, "", Vector2.zero), model = model, mesh = model.GetComponentInChildren<MeshRenderer>()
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

        void PositionCamera()
        {
            center.x = Mathf.Clamp(center.x, -15.5f, 12);
            center.z = Mathf.Clamp(center.z, -11.26f, 13);
            var cam = mapCamera.transform;
            cam.rotation = Quaternion.Euler(Input.GetKey(KeyCode.LeftShift) ? 86 : 43, 0, 0);
            cam.position = center - cam.forward * 19;
        }

        void CameraInput()
        {
            var offset = new Vector3(Input.GetAxisRaw("Horizontal"), 0, Input.GetAxisRaw("Vertical"));
            if (offset.sqrMagnitude > 0)
            {
                follow = false;
                center += offset.normalized * (panSpeed * Time.deltaTime);
            }
            mapCamera.orthographicSize = Mathf.Clamp(mapCamera.orthographicSize -
                Input.mouseScrollDelta.y * .48f, zoomRange.x, zoomRange.y);
            if (Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2))
            {
                dragging = true;
                follow = false;
                dragStart = Input.mousePosition;
                dragOrigin = center;
            }
            dragging &= Input.GetMouseButton(1) || Input.GetMouseButton(2);
            if (dragging)
            {
                var d = (dragStart - Input.mousePosition) * (2 * mapCamera.orthographicSize / Mathf.Max(1,Screen.height));
                center = dragOrigin + new Vector3(d.x,0,d.y / mapCamera.transform.up.y);
            }
            if (Input.GetKeyDown(KeyCode.Space)) follow = true;
            if (follow) center = Vector3.Lerp(center, new Vector3(player.position.x,0,player.position.z),
                1 - Mathf.Exp(-9 * Time.deltaTime));
            PositionCamera();
        }

        void Update()
        {
            if (fighting) return;
            if (MenuInput()) { combatPrompt.gameObject.SetActive(false); return; }
            Step(Time.deltaTime);
            CameraInput();
            var ray = mapCamera.ScreenPointToRay(Input.mousePosition);
            hovered = grid.Pick(ray);
            float nearest = float.PositiveInfinity;
            foreach (var pair in encounters)
            {
                var mesh = pair.Value.mesh;
                if (mesh.bounds.IntersectRay(ray, out float dist) && dist < nearest)
                {
                    hovered = pair.Key;
                    nearest = dist;
                }
            }
            hover.enabled = hovered >= 0;
            if (hover.enabled) hover.transform.position = grid.cells[hovered].Top;
            if (Input.GetMouseButtonDown(0) && hovered >= 0 && !EventSystem.current.IsPointerOverGameObject()) MoveTo(hovered);
            if (route.Count > 0) { prompt.enabled = false; combatPrompt.gameObject.SetActive(false); return; }
            var target = Nearby();
            if (Input.GetKeyDown(KeyCode.E) && target >= 0) { Interact(target); return; }
            bool hostile = target >= 0 && Hostile(encounters[target].item.Type);
            if (hostile) ShowCombatPrompt(encounters[target]);
            else combatPrompt.gameObject.SetActive(false);
            if (Time.time >= messageUntil)
            {
                prompt.enabled = !hostile && target >= 0;
                if (prompt.enabled) prompt.text = "E  ·  " + encounters[target].item.Title;
            }
            var pos = mapCamera.WorldToScreenPoint(player.position);
            prompt.rectTransform.position = new Vector3(pos.x, hostile ? Screen.height*.15f : pos.y - Screen.height*.055f, 0);
        }

        int Nearby()
        {
            if (InReach(hovered)) return hovered;
            if (InReach(focus)) return focus;
            foreach (var index in encounters.Keys) if (InReach(index)) return index;
            return -1;
        }

        bool InReach(int index) => encounters.ContainsKey(index) &&
            (index == current || (grid.Adjacent(current,index) &&
            Vector3.Distance(grid.cells[index].Top, grid.cells[current].Top) < 1.6f));

        public void MoveTo(int goal)
        {
            if (fighting || goal < 0 || goal >= grid.cells.Length) return;
            focus = goal;
            messageUntil = 0;
            // A new click can redirect an ongoing walk after its current edge.
            var start = route.Count > 0 ? route[0] : current;
            var path = grid.Route(start,goal,encounters.ContainsKey);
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
            prompt = new GameObject("Hint",typeof(RectTransform)).AddComponent<UnityEngine.UI.Text>();
            prompt.transform.SetParent(feedback.transform,false);
            font = Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","SimHei","Arial"},32);
            prompt.font = font;
            prompt.fontSize = 19;
            prompt.fontStyle = FontStyle.Bold;
            prompt.alignment = TextAnchor.MiddleCenter;
            prompt.rectTransform.sizeDelta = new Vector2(380,55);
            prompt.raycastTarget = false;
            prompt.gameObject.AddComponent<UnityEngine.UI.Outline>().effectColor = Color.black;
            prompt.enabled = false;
        }

        void Notify(string text)
        {
            messageUntil = Time.time + 2.4f;
            prompt.enabled = true;
            prompt.text = text;
        }

        public void Interact(int index)
        {
            if (page != 0 || fighting || route.Count != 0 || !InReach(index)) return;
            var target = encounters[index];
            var item = target.item;
            if (Hostile(item.Type))
            {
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
            }

        }

        RectTransform combatPrompt;
        UnityEngine.UI.Text foeName;

        void BuildCombatPrompt()
        {
            combatPrompt = Box(feedback.transform,"Engage",0,0,310,54);
            combatPrompt.anchorMin = combatPrompt.anchorMax = combatPrompt.pivot = Vector2.one*.5f;
            Plate(combatPrompt,0,0,310,54,Ink);
            Plate(combatPrompt,0,52,310,2,Brass);
            Plate(combatPrompt,10,8,38,36,Brass);
            Label(combatPrompt,"E",10,8,38,36,24,Ink,true).fontStyle = FontStyle.Bold;
            Label(combatPrompt,"开始战斗",60,0,96,52,21,Pearl);
            Plate(combatPrompt,157,14,1,24,Slate);
            foeName = Label(combatPrompt,"",164,0,142,52,17,Brass,true);
            combatPrompt.gameObject.SetActive(false);
        }

        void ShowCombatPrompt(Encounter target)
        {
            if (!combatPrompt.gameObject.activeSelf) combatPrompt.gameObject.SetActive(true);
            foeName.text = target.item.Title;
            var pos = mapCamera.WorldToScreenPoint(target.mesh.bounds.center);
            float scale = feedback.scaleFactor;
            pos.x = Mathf.Clamp(pos.x,168*scale,Screen.width-168*scale);
            float above = Mathf.Max(mapCamera.WorldToScreenPoint(target.mesh.bounds.max).y,
                mapCamera.WorldToScreenPoint(player.position+Vector3.up*1.02f).y)+46*scale;
            pos.y = Mathf.Clamp(above,62*scale,Screen.height-108*scale);
            pos.z = 0;
            combatPrompt.position = pos;
        }

        System.Collections.IEnumerator EnterBattle(int index, MapEventState item)
        {
            fighting = true;
            dragging = false;
            prompt.enabled = hover.enabled = false;
            combatPrompt.gameObject.SetActive(false);
            titleGroup.gameObject.SetActive(false);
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
            Plate(emblem,0,81,600,138,Ink);
            Plate(emblem,0,81,600,2,Brass);
            Plate(emblem,0,217,600,2,Brass);
            Label(emblem,"战   斗   开   始",0,93,600,32,21,Brass,true);
            Label(emblem,item.Title,0,124,600,79,48,Pearl,true).fontStyle = FontStyle.Bold;
            var battle = GetComponent<TacticalBattleDemo>() ?? gameObject.AddComponent<TacticalBattleDemo>();
            for (int phase=0;phase<2;phase++)
            {
                float duration = phase==0 ? .32f : .38f;
                for (float t=0;t<1;t+=Time.unscaledDeltaTime/duration)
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
                battle.Initialize(feedback,mapCamera,worldRoot,run,item,(won,reason) =>
                {
                    fighting = false;
                    shortcuts.gameObject.SetActive(true);
                    RenderSettings.ambientLight = ambient;
                    if (!won) { Notify("已撤退，可再次挑战"); return; }
                    Remove(index);
                    if (item.Type == MapEventType.Boss) { run.BossDefeated = true; Notify("亚瑟王已击败"); }
                    else if (item.Type == MapEventType.MordredChallenge)
                    { run.MordredRecruited = true; Notify("莫德雷德已加入"); }
                    else { run.DragonTeeth++; Notify(run.Kit.Award() ? "龙牙 +1  ·  获得龙鳞护符" : "战斗胜利  ·  龙牙 +1"); }
                });
                battle.enabled = false;
                yield return new WaitForSecondsRealtime(.34f);
            }
            Destroy(curtain);
            battle.enabled = true;
        }

        void Remove(int index)
        {
            Destroy(encounters[index].model.gameObject);
            encounters.Remove(index);
        }
    }
}
