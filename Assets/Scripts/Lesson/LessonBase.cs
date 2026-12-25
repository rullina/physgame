using System.Collections.Generic;
using Meadow.Movement;
using Meadow.Ui;
using UnityEngine;

namespace Meadow.Lesson
{
    /// <summary>
    /// What every lesson shares: one lesson open at a time, taking over the camera from the movement test,
    /// arrows, labels and the text panel. Scene and art assets are not edited.
    /// </summary>
    public abstract class LessonBase : MonoBehaviour
    {
        protected const string SceneName = "Meadow";

        protected sealed class Arrow
        {
            public Transform Root, Shaft, Head;
            public Vector3 LabelAt;

            public void Set(Vector3 from, Vector3 direction, float length)
            {
                LabelAt = from + direction * length * .5f;
                bool visible = length > .08f;
                Root.gameObject.SetActive(visible);
                if (!visible) return;
                float head = Mathf.Min(.28f, length * .6f);
                Root.SetPositionAndRotation(from, Quaternion.FromToRotation(Vector3.right, direction));
                Shaft.localScale = new Vector3(length - head, 1, 1);
                Head.localPosition = new Vector3(length - head, 0, 0);
                Head.localScale = new Vector3(head / .28f, 1, 1);
            }

            public void Hide() => Root.gameObject.SetActive(false);
        }

        static LessonBase current;

        public static bool AnyOpen => current;
        /// <summary>Set while something else must keep the screen, such as a shot in the catapult level.</summary>
        public static bool Blocked { get; set; }
        /// <summary>Set when a level lists the lesson keys on its own screen, so no corner prompts are drawn.</summary>
        public static bool ListedElsewhere { get; set; }
        protected bool IsOpen => current == this;

        protected Camera view;
        protected Material paint;
        protected Collider terrain;
        protected GameObject stage;

        MeadowMovementTest movement;
        OrbitCamera orbit;
        readonly List<Renderer> hidden = new List<Renderer>();
        Vector3 savedPosition;
        Quaternion savedRotation;
        float savedFov;

        protected static float Gravity => -Physics.gravity.y;

        /// <summary>Creates the lesson's objects under the stage, once.</summary>
        protected abstract void BuildStage();

        // ---- Opening and closing ----------------------------------------------------------

        /// <summary>False when another lesson is open or the scene lacks what the lesson needs.</summary>
        protected bool Enter()
        {
            if (current || Blocked) return false;
            view = Camera.main;
            if (!view || !Prepare()) return false;

            movement = Object.FindAnyObjectByType<MeadowMovementTest>();
            if (movement && !movement.enabled) movement = null;
            if (movement) movement.enabled = false;
            var explorer = Object.FindAnyObjectByType<ExplorerRagdoll>();
            hidden.Clear();
            if (explorer)
            {
                explorer.Wish = Vector3.zero;
                explorer.Sprint = false;
                foreach (var renderer in explorer.GetComponentsInChildren<Renderer>())
                {
                    if (!renderer.enabled) continue;
                    renderer.enabled = false;
                    hidden.Add(renderer);
                }
            }
            orbit = view.GetComponent<OrbitCamera>();
            if (orbit && !orbit.enabled) orbit = null;
            if (orbit) orbit.enabled = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            savedPosition = view.transform.position;
            savedRotation = view.transform.rotation;
            savedFov = view.fieldOfView;
            stage.SetActive(true);
            current = this;
            return true;
        }

        /// <summary>
        /// Puts the camera on the stage. Narrow windows widen the angle so that halfWidth,
        /// per meter of distance, stays on screen.
        /// </summary>
        protected void Look(Vector3 position, float pitch, float halfWidth)
        {
            view.transform.SetPositionAndRotation(position, Quaternion.Euler(pitch, 0, 0));
            view.fieldOfView = Mathf.Max(45, 2 * Mathf.Atan(halfWidth / view.aspect) * Mathf.Rad2Deg);
        }

        protected void Leave()
        {
            current = null;
            stage.SetActive(false);
            view.transform.SetPositionAndRotation(savedPosition, savedRotation);
            view.fieldOfView = savedFov;
            foreach (var renderer in hidden)
                if (renderer) renderer.enabled = true;
            hidden.Clear();
            if (orbit) orbit.enabled = true;
            if (movement) movement.enabled = true;
        }

        bool Prepare()
        {
            if (stage) return true;
            var pasture = GameObject.Find("Pasture");
            if (!pasture)
            {
                Debug.LogError("Lessons need the Pasture mesh in Meadow.");
                return false;
            }
            paint = pasture.GetComponent<MeshRenderer>().sharedMaterial;
            terrain = pasture.GetComponent<MeshCollider>();
            if (!terrain)
            {
                var added = pasture.AddComponent<MeshCollider>();
                added.sharedMesh = pasture.GetComponent<MeshFilter>().sharedMesh;
                terrain = added;
                Physics.SyncTransforms();
            }
            stage = new GameObject(name + " stage");
            stage.transform.SetParent(transform, false);
            BuildStage();
            stage.SetActive(false);
            return true;
        }

        protected bool GroundHeight(float x, float z, out float height)
        {
            bool found = terrain.Raycast(new Ray(new Vector3(x, 20, z), Vector3.down), out var hit, 40);
            height = found ? hit.point.y : 0;
            return found;
        }

        // ---- Drawing ----------------------------------------------------------------------

        protected Arrow MakeArrow(string label, Color color)
        {
            var shapes = new LessonShapes();
            var root = new GameObject(label).transform;
            root.SetParent(stage.transform, false);

            shapes.Box(new Vector3(.5f, 0, 0), new Vector3(1, .09f, .09f), color, Quaternion.identity);
            var shaft = LessonShapes.Show("Shaft", shapes.Build("Shaft"), paint, root, false).transform;

            // A four-sided point, .28 long.
            var tip = new Vector3(.28f, 0, 0);
            var corners = new[]
            {
                new Vector3(0, .16f, 0), new Vector3(0, 0, .16f), new Vector3(0, -.16f, 0), new Vector3(0, 0, -.16f)
            };
            var middle = new Vector3(.07f, 0, 0);
            for (int i = 0; i < 4; i++) shapes.Triangle(corners[i], corners[(i + 1) % 4], tip, color, middle);
            shapes.Quad(corners[0], corners[1], corners[2], corners[3], color, middle);
            var head = LessonShapes.Show("Head", shapes.Build("Head"), paint, root, false).transform;

            return new Arrow { Root = root, Shaft = shaft, Head = head };
        }

        // ---- Text -------------------------------------------------------------------------

        /// <summary>Scales the interface with the window. Returns the scale and the scaled size.</summary>
        protected static float Interface(out float width, out float height)
        {
            float scale = Mathf.Max(1, Screen.height / 900f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            GUI.skin.font = MeadowUi.Body;
            width = Screen.width / scale;
            height = Screen.height / scale;
            return scale;
        }

        protected static GUIStyle ButtonStyle() => new GUIStyle(GUI.skin.button) { fontSize = 17 };

        /// <summary>The message at the top of the screen. Returns its height.</summary>
        protected static float Panel(string message, float width)
        {
            var box = new GUIStyle(GUI.skin.box)
            {
                fontSize = 17, wordWrap = true, alignment = TextAnchor.UpperCenter,
                padding = new RectOffset(14, 14, 10, 10)
            };
            float panel = Mathf.Min(760, width - 40);
            var text = new GUIContent(message);
            float tall = box.CalcHeight(text, panel);
            GUI.Box(new Rect((width - panel) / 2, 12, panel, tall), text, box);
            return tall;
        }

        /// <summary>Three answers and a skip under the panel. Returns the clicked answer, -1 for skip, or null.</summary>
        protected static int? Choices(Question question, float width, float tall)
        {
            var button = ButtonStyle();
            int? picked = null;
            for (int i = 0; i < question.Choices.Length; i++)
                if (GUI.Button(new Rect(width / 2 - 340 + i * 230, 22 + tall, 220, 40),
                        $"{i + 1}   {question.Choices[i]}", button))
                    picked = i;
            if (GUI.Button(new Rect(width / 2 - 80, 70 + tall, 160, 30), "Enter   Skip", button)) picked = -1;
            return picked;
        }

        protected void Label(Vector3 world, string text, Color color, float scale)
        {
            var screen = view.WorldToScreenPoint(world);
            if (screen.z <= 0) return;
            var style = new GUIStyle(GUI.skin.box) { fontSize = 16, alignment = TextAnchor.MiddleCenter };
            style.normal.textColor = color;
            var size = style.CalcSize(new GUIContent(text));
            float x = screen.x / scale, y = (Screen.height - screen.y) / scale;
            GUI.Box(new Rect(x - size.x / 2 - 6, y - size.y - 10, size.x + 12, size.y + 4), text, style);
        }
    }
}
