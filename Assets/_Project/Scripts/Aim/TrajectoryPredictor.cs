using System.Collections.Generic;
using UnityEngine;

namespace Game.Gameplay
{
    public class TrajectoryPredictor
    {
        public List<Vector3> Predict(Vector3 origin, Vector3 velocity, Vector3 gravity, float groundY, int maxPoints = 30, float timeStep = 0.08f)
        {
            var points = new List<Vector3>(maxPoints) { origin };
            var position = origin;
            var currentVelocity = velocity;

            for (int i = 1; i < maxPoints; i++)
            {
                currentVelocity += gravity * timeStep;
                position += currentVelocity * timeStep;
                points.Add(position);

                if (position.y <= groundY)
                    break;
            }

            return points;
        }
    }
}
