using UnityEngine;

namespace Game.Gameplay
{
    [RequireComponent(typeof(LineRenderer))]
    public class TrajectoryLineRenderer : MonoBehaviour
    {
        LineRenderer lineRenderer;

        void Awake()
        {
            lineRenderer = GetComponent<LineRenderer>();
            lineRenderer.enabled = false;
        }

        public void Show(Vector3[] points)
        {
            lineRenderer.enabled = true;
            lineRenderer.positionCount = points.Length;
            lineRenderer.SetPositions(points);
        }

        public void Hide()
        {
            lineRenderer.enabled = false;
        }
    }
}
