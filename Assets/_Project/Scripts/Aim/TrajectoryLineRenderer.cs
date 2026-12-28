using System.Collections.Generic;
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

        public void Show(List<Vector3> points)
        {
            lineRenderer.enabled = true;
            lineRenderer.positionCount = points.Count;
            lineRenderer.SetPositions(points.ToArray());
        }

        public void Hide()
        {
            lineRenderer.enabled = false;
        }
    }
}
