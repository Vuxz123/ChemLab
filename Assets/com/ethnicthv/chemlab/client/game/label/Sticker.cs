using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.api.core.game;
using TMPro;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.label
{
    /// <summary>
    /// A paper label that is stuck on something and bent around it. Without a text there is no paper.
    /// </summary>
    public class Sticker : MonoBehaviour, IHasName
    {
        // The text is in front of the paper, and does not reach its edge
        private const float TextLift = 0.014f;
        private const float TextPart = 0.9f;

        [SerializeField] private MeshFilter paper;
        [SerializeField] private TextMeshPro text;
        [SerializeField] private LabelShape shape;
        [Tooltip("Whether the player has put it there, and can take it off")]
        [SerializeField] private bool isFree;

        private Mesh _mesh;

        public bool IsFree => isFree;
        public LabelShape Shape => shape;

        public string Text
        {
            get => text.text;
            set
            {
                text.text = value;
                paper.gameObject.SetActive(!string.IsNullOrEmpty(value));
            }
        }

        private void Awake()
        {
            if (shape is { Size: { x: > 0 } }) ShowShape();
        }

        private void OnDestroy()
        {
            text.OnPreRenderText -= Bend;
            if (_mesh != null) DestroyImmediate(_mesh);
        }

        /// <summary>
        /// Put it on a surface.
        /// </summary>
        public void Stick(Transform owner, LabelShape newShape)
        {
            shape = newShape;
            transform.SetPositionAndRotation(shape.Pose.position, shape.Pose.rotation);
            transform.SetParent(owner, true);
            ShowShape();
        }

        /// <returns> The labels on this tool, but not those on tools that stand on it </returns>
        public static IEnumerable<Sticker> FindOn(Component tool)
        {
            return tool.GetComponentsInChildren<Sticker>().Where(label =>
                label.Text != "" && label.GetComponentInParent<IInteractable>() as Component == tool);
        }

        /// <returns> The label that this ray goes through, null if there is none </returns>
        public static Sticker FindAt(Collider target, Ray ray)
        {
            var tool = target.GetComponentInParent<IInteractable>() as Component;
            var labels = tool != null ? FindOn(tool) : LabelSurface.FindOwner(target).GetComponentsInChildren<Sticker>();
            return labels.Where(label => label.isFree && label.Contains(ray))
                .OrderBy(label => Vector3.Distance(label.transform.position, ray.origin)).FirstOrDefault();
        }

        public string GetName()
        {
            return Text;
        }

        /// <param name="newName"> Without a text, a label of the player is taken off </param>
        public void SetName(string newName)
        {
            Text = newName;
            if (isFree && string.IsNullOrEmpty(newName)) Destroy(gameObject);
        }

        private bool Contains(Ray ray)
        {
            //Note: not from behind
            if (Vector3.Dot(ray.direction, transform.forward) <= 0) return false;
            if (!new Plane(transform.forward, transform.position).Raycast(ray, out var distance)) return false;
            var place = transform.InverseTransformPoint(ray.GetPoint(distance));
            return Mathf.Abs(place.x) < shape.Size.x / 2 && Mathf.Abs(place.y) < shape.Size.y / 2;
        }

        private void ShowShape()
        {
            if (_mesh != null) DestroyImmediate(_mesh);
            text.OnPreRenderText -= Bend;
            text.OnPreRenderText += Bend;
            _mesh = shape.CreatePaper();
            paper.sharedMesh = _mesh;
            text.rectTransform.sizeDelta = TextPart * shape.Size;
            Text = text.text;
            text.ForceMeshUpdate();
        }

        //Note: letters are bent every time that the text is laid out
        private void Bend(TMP_TextInfo info)
        {
            if (shape == null || shape.Size.x <= 0) return;
            foreach (var mesh in info.meshInfo)
            {
                if (mesh.vertices == null) continue;
                for (var i = 0; i + 3 < Mathf.Min(mesh.vertexCount, mesh.vertices.Length); i += 4) BendLetter(mesh.vertices, i);
            }
        }

        // A letter stays flat, so over an edge it is lifted until the paper is behind all of it. Its corners go around,
        // from the lower left one
        private void BendLetter(Vector3[] vertices, int first)
        {
            const int steps = 6;
            var (low, high) = (vertices[first], vertices[first + 2]);
            for (var i = first; i < first + 4; i++) vertices[i] = shape.Bend(new Vector3(vertices[i].x, vertices[i].y));
            var corner = vertices[first];
            var outside = -Vector3.Cross(vertices[first + 1] - corner, vertices[first + 2] - corner).normalized;
            if (Vector3.Dot(outside, Vector3.back) < 0) outside = -outside;
            var lift = 0f;
            for (var column = 0; column <= steps; column++)
            for (var row = 0; row <= steps; row++)
            {
                var flat = new Vector3(Mathf.Lerp(low.x, high.x, (float)column / steps), Mathf.Lerp(low.y, high.y, (float)row / steps));
                lift = Mathf.Max(lift, Vector3.Dot(shape.Bend(flat) - corner, outside));
            }

            for (var i = first; i < first + 4; i++) vertices[i] += (lift + TextLift) * outside;
        }
    }
}
