using System;
using System.Linq;
using NpcDemo.Game;
using NpcDemo.Presentation;
using NpcDemo.Presentation.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NpcDemo.Editor.SceneBuild
{
    /// <summary>
    /// Builds <c>Assets/Scenes/Thornfield.unity</c> from <see cref="WorldLayout"/>: a greybox room (floor, walls,
    /// spawn marker) per location and a trigger volume per door. The scene is generated from data, never
    /// hand-edited (D-003). A rebuild from the same layout is content-identical (ISSUE-002, D-013): the
    /// hierarchy, components and serialized values match, though Unity's random local fileIDs do not.
    /// </summary>
    public static class WorldSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/Thornfield.unity";
        public const string CameraName = "WorldCamera";
        public const string FollowCameraName = "FollowCamera";
        public const string DialogueCameraName = "DialogueCamera";
        public const string DialogueViewName = "DialogueView";
        public const string LightName = "WorldLight";
        public const string SpawnName = "Spawn";
        public const string FloorName = "Floor";

        public const string WorldTravelName = "WorldTravel";
        public const string PlayerName = "Player";
        private const string PlayerBodyName = "PlayerBody";
        public const string PanelName = "DialoguePanel";
        public const string DialogueBoxName = "DialogueBox";
        private const string StartLocationId = "loc_tavern";
        private const string AnimatorControllerPath = "Assets/Game/Presentation/Resources/NpcAnimatorController.controller";
        private const float PlayerHeight = 1.8f;
        private const float PlayerRadius = 0.3f;
        private const float PlayerLift = 0.1f;
        private const string DoorPanelName = "DoorPanel";
        private const string DoorSignName = "DoorSign";
        private const float DoorPanelDepth = 0.1f;
        private const float DoorPanelFill = 0.9f;
        private const float DoorSignLift = 0.3f;
        private const float DoorSignInset = 0.5f;
        private const string DoorSignShader = "NpcDemo/DoorSignText";
        private const string DoorSignMaterialPath = "Assets/Game/Presentation/Shaders/DoorSign.mat";
        private const float DoorSignCharacterSize = 0.1f;
        private const int DoorSignFontSize = 40;
        private const float WallThickness = 0.3f;
        private const float FloorThickness = 0.2f;
        private static readonly string[] WallNames = { "Wall_North", "Wall_South", "Wall_East", "Wall_West" };
        private static readonly Vector3 CameraPosition = new Vector3(0f, 12f, -16f);
        private static readonly Vector3 CameraEuler = new Vector3(35f, 0f, 0f);
        private static readonly Vector3 LightEuler = new Vector3(50f, -30f, 0f);

        /// <summary>
        /// Regenerates the Thornfield scene at <see cref="ScenePath"/> from <see cref="WorldLayout.LayoutPath"/>
        /// and leaves it open. Refuses when an open scene has unsaved changes, so it never discards work.
        /// </summary>
        [MenuItem("NpcDemo/Build/World Scene")]
        public static void Build()
        {
            var dirty = Enumerable.Range(0, SceneManager.sceneCount)
                .Select(SceneManager.GetSceneAt)
                .Where(s => s.isDirty)
                .Select(s => string.IsNullOrEmpty(s.path) ? "(untitled)" : s.path)
                .ToArray();
            if (dirty.Length > 0)
            {
                throw new InvalidOperationException(
                    $"WorldSceneBuilder: save or discard changes first in {string.Join(", ", dirty)}");
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Populate(scene, WorldLayout.Load(WorldLayout.LayoutPath));
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new InvalidOperationException($"WorldSceneBuilder: could not save {ScenePath}");
            }
        }

        /// <summary>Adds the shared rig and a greybox room per location in <paramref name="layout"/>.</summary>
        public static void Populate(Scene scene, WorldLayout layout)
        {
            if (layout == null)
            {
                throw new ArgumentNullException(nameof(layout));
            }

            AddCamera(scene);
            AddLight(scene);
            foreach (var loc in layout.locations)
            {
                AddRoom(scene, loc, layout);
            }
            var panel = AddDialoguePanel(scene);
            var player = AddPlayer(scene, layout, panel);
            AddFollowCamera(scene, player, panel);
            AddDialogueView(scene, panel);
            Root(scene, DialogueBoxName).AddComponent<DialogueBox>().Panel = panel;
            AddNpcBodies(scene, NpcBodyMap.Load(NpcBodyMap.DataPath));
            AddWorldTravel(scene, layout);
            LightingBuilder.Apply(scene);
        }

        private static void AddWorldTravel(Scene scene, WorldLayout layout)
        {
            var go = Root(scene, WorldTravelName);
            var subtitle = go.AddComponent<ArrivalSubtitle>();
            go.AddComponent<ArrivalSubtitleView>();
            var travel = go.AddComponent<WorldTravel>();
            travel.StartLocationId = StartLocationId;
            travel.Subtitle = subtitle;
            var roots = scene.GetRootGameObjects();
            foreach (var loc in layout.locations)
            {
                travel.Destinations.Add(new WorldTravel.Destination
                {
                    Id = loc.id,
                    BackRoom = loc.backRoom,
                    ArrivalLine = loc.arrivalLine ?? string.Empty,
                    Spawn = roots.Single(r => r.name == loc.id).transform.Find(SpawnName),
                });
            }
        }

        private static DialoguePanel AddDialoguePanel(Scene scene) =>
            Root(scene, PanelName).AddComponent<DialoguePanel>();

        private static GameObject AddPlayer(Scene scene, WorldLayout layout, DialoguePanel panel)
        {
            var start = layout.locations.Single(l => l.id == StartLocationId);
            var go = Root(scene, PlayerName);
            go.tag = "Player";
            go.transform.position = start.spawn + Vector3.up * PlayerLift;
            var cc = go.AddComponent<CharacterController>();
            cc.height = PlayerHeight;
            cc.radius = PlayerRadius;
            cc.center = new Vector3(0f, PlayerHeight / 2f, 0f);
            AddPlayerBody(go.transform);
            go.AddComponent<PlayerController>();
            go.AddComponent<Interactor>();
            go.AddComponent<InteractionDialogue>().Panel = panel;
            return go;
        }

        private static void AddPlayerBody(Transform player)
        {
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = PlayerBodyName;
            UnityEngine.Object.DestroyImmediate(body.GetComponent<Collider>());
            body.transform.SetParent(player, false);
            body.transform.localPosition = new Vector3(0f, PlayerHeight / 2f, 0f);
            body.transform.localScale = new Vector3(PlayerRadius * 2f, PlayerHeight / 2f, PlayerRadius * 2f);
        }

        private static void AddFollowCamera(Scene scene, GameObject player, DialoguePanel panel)
        {
            var follow = Root(scene, FollowCameraName).AddComponent<FollowCamera>();
            follow.Target = player.transform;
            follow.Panel = panel;
        }

        private static void AddDialogueView(Scene scene, DialoguePanel panel)
        {
            var cameraObject = Root(scene, DialogueCameraName);
            var dialogueCamera = cameraObject.AddComponent<DialogueCamera>();
            var view = Root(scene, DialogueViewName).AddComponent<DialogueView>();
            view.Panel = panel;
            view.DialogueCamera = dialogueCamera;
        }

        private static void AddNpcBodies(Scene scene, NpcBodyMap map)
        {
            var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(AnimatorControllerPath);
            foreach (var entry in map.Entries.Where(e => e.IsPlaced))
            {
                var path = $"Assets/Art/Characters/{entry.NpcId}/character.fbx";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path)
                    ?? throw new InvalidOperationException($"WorldSceneBuilder: missing body {path}");
                var body = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                body.name = entry.NpcId;
                body.transform.position = entry.Position;
                var animator = body.GetComponentInChildren<Animator>();
                animator.runtimeAnimatorController = controller;
                var host = animator.gameObject;
                host.AddComponent<NpcBody>();
                if (DialogueCamera.HasUsableBlendshapes(body.transform)) body.AddComponent<FaceDriver>();
                host.AddComponent<NpcMarker>().NpcId = entry.NpcId;
                var trigger = host.AddComponent<CapsuleCollider>();
                trigger.isTrigger = true;
                trigger.height = PlayerHeight;
                trigger.radius = PlayerRadius;
                trigger.center = new Vector3(0f, PlayerHeight / 2f, 0f);
            }
        }

        private static GameObject Root(Scene scene, string name)
        {
            var go = new GameObject(name);
            SceneManager.MoveGameObjectToScene(go, scene);
            return go;
        }

        private static void AddCamera(Scene scene)
        {
            var go = Root(scene, CameraName);
            go.tag = "MainCamera";
            go.AddComponent<Camera>();
            FollowCamera.AddBrain(go);
            go.transform.SetPositionAndRotation(CameraPosition, Quaternion.Euler(CameraEuler));
        }

        private static void AddLight(Scene scene)
        {
            var go = Root(scene, LightName);
            go.AddComponent<Light>().type = LightType.Directional;
            go.transform.rotation = Quaternion.Euler(LightEuler);
        }

        private static void AddRoom(Scene scene, WorldLayout.Location loc, WorldLayout layout)
        {
            var room = Root(scene, loc.id);
            room.transform.position = loc.position;

            AddFloor(room.transform, loc);
            AddWalls(room.transform, loc);
            AddSpawn(room.transform, loc);
            foreach (var door in loc.doors)
            {
                AddDoor(room.transform, door, DisplayName(layout, door.to));
            }
            AddPlacements(room.transform, loc);
        }

        private static void AddPlacements(Transform room, WorldLayout.Location loc)
        {
            if (loc.placements == null || loc.placements.Count == 0) return;
            var gallery = GalleryData.Load(GalleryData.GalleryDataPath);
            for (var i = 0; i < loc.placements.Count; i++)
            {
                var placement = loc.placements[i];
                var entry = gallery.entries.SingleOrDefault(e => e.id == placement.assetId)
                    ?? throw new InvalidOperationException(
                        $"WorldSceneBuilder: placement {i} in {loc.id} names '{placement.assetId}', not in art_gallery.json");
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(entry.path)
                    ?? throw new InvalidOperationException(
                        $"WorldSceneBuilder: gallery asset '{entry.id}' has no prefab at {entry.path}");
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, room);
                instance.name = $"{entry.id}_{i:D3}";
                var rotation = Quaternion.Euler(0f, placement.rotationY, 0f);
                if (entry.HasUprightRotation) rotation *= Quaternion.Euler(entry.uprightRotation);
                instance.transform.SetLocalPositionAndRotation(placement.position, rotation);
                if (entry.HasUprightRotation)
                    GallerySceneBuilder.RestOnFloor(instance, room.position.y + placement.position.y);
            }
        }

        private static void AddFloor(Transform room, WorldLayout.Location loc)
        {
            var floor = Box(FloorName, room);
            floor.transform.localPosition = new Vector3(0f, -FloorThickness / 2f, 0f);
            floor.transform.localScale = new Vector3(loc.size.x, FloorThickness, loc.size.z);
        }

        private static void AddWalls(Transform room, WorldLayout.Location loc)
        {
            var halfX = loc.size.x / 2f + WallThickness / 2f;
            var halfZ = loc.size.z / 2f + WallThickness / 2f;
            var midY = loc.size.y / 2f;
            var centres = new[]
            {
                new Vector3(0f, midY, halfZ),
                new Vector3(0f, midY, -halfZ),
                new Vector3(halfX, midY, 0f),
                new Vector3(-halfX, midY, 0f),
            };
            var scales = new[]
            {
                new Vector3(loc.size.x + 2f * WallThickness, loc.size.y, WallThickness),
                new Vector3(loc.size.x + 2f * WallThickness, loc.size.y, WallThickness),
                new Vector3(WallThickness, loc.size.y, loc.size.z),
                new Vector3(WallThickness, loc.size.y, loc.size.z),
            };
            for (var i = 0; i < WallNames.Length; i++)
            {
                var wall = Box(WallNames[i], room);
                wall.transform.localPosition = centres[i];
                wall.transform.localScale = scales[i];
            }
        }

        private static void AddSpawn(Transform room, WorldLayout.Location loc)
        {
            var spawn = new GameObject(SpawnName);
            spawn.transform.SetParent(room, false);
            spawn.transform.localPosition = loc.spawn - loc.position;
        }

        private static void AddDoor(Transform room, WorldLayout.Door door, string destination)
        {
            var go = new GameObject(door.id);
            go.transform.SetParent(room, false);
            go.transform.localPosition = door.position - room.position;
            var trigger = go.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = door.size;
            go.AddComponent<TravelDoor>().DestinationId = door.to;
            AddDoorPanel(go.transform, door);
            AddDoorSign(go.transform, door, destination);
        }

        private static void AddDoorPanel(Transform door, WorldLayout.Door data)
        {
            var panel = Box(DoorPanelName, door);
            UnityEngine.Object.DestroyImmediate(panel.GetComponent<Collider>());
            panel.transform.localScale = new Vector3(
                data.size.x > data.size.z ? data.size.x * DoorPanelFill : DoorPanelDepth,
                data.size.y * DoorPanelFill,
                data.size.z > data.size.x ? data.size.z * DoorPanelFill : DoorPanelDepth);
        }

        private static void AddDoorSign(Transform door, WorldLayout.Door data, string displayName)
        {
            var sign = new GameObject(DoorSignName);
            sign.transform.SetParent(door, false);
            var outward = data.size.x > data.size.z
                ? new Vector3(0f, 0f, Mathf.Sign(door.localPosition.z))
                : new Vector3(Mathf.Sign(door.localPosition.x), 0f, 0f);
            sign.transform.localPosition = new Vector3(0f, data.size.y / 2f + DoorSignLift, 0f) - outward * DoorSignInset;
            var text = sign.AddComponent<TextMesh>();
            text.text = displayName;
            text.anchor = TextAnchor.MiddleCenter;
            text.characterSize = DoorSignCharacterSize;
            text.fontSize = DoorSignFontSize;
            text.color = Color.white;
            sign.transform.localRotation = Quaternion.LookRotation(outward);
            sign.GetComponent<MeshRenderer>().sharedMaterial = DoorSignMaterial();
            sign.AddComponent<DoorSignFont>();
        }

        private static Material DoorSignMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(DoorSignMaterialPath);
            if (material != null) return material;
            material = new Material(Shader.Find(DoorSignShader)
                ?? throw new InvalidOperationException($"WorldSceneBuilder: shader {DoorSignShader} not found"));
            AssetDatabase.CreateAsset(material, DoorSignMaterialPath);
            return material;
        }

        private static string DisplayName(WorldLayout layout, string id) =>
            layout.locations.Single(l => l.id == id).displayName;

        private static GameObject Box(string name, Transform parent)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            return go;
        }
    }
}
