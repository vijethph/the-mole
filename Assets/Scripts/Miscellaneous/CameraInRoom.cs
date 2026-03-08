using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public class CameraInRoom : MonoBehaviour
{
    Light2D freeform;

    [SerializeField] private float size = 5;
    [SerializeField] private float coneAngle = 45f;

    void Start()
    {
        freeform = GetComponentInChildren<Light2D>();
        SetupConeLight();
    }

    void SetupConeLight()
    {
        freeform.lightType = Light2D.LightType.Freeform;

        float halfAngle = coneAngle / 2f;
        float angleStep = coneAngle / 20f;
        List<Vector3> points = new List<Vector3>
        {
            Vector3.zero
        };

        for (float angle = -halfAngle; angle <= halfAngle; angle += angleStep)
        {
            float rad = Mathf.Deg2Rad * angle;
            Vector3 dir = new Vector2(Mathf.Sin(rad), Mathf.Cos(rad));
            dir = dir*size;
            points.Add(dir);
        }

        freeform.SetShapePath(points.ToArray());
    }

    void OnDrawGizmos()
    {
        Gizmos.color = Color.yellow;
        float halfAngle = coneAngle / 2f;

        Vector3 origin = transform.position;
        Vector3 upDir = transform.up*size;

        Vector3 leftEdge = Quaternion.Euler(0, 0, halfAngle) * upDir;
        Vector3 rightEdge = Quaternion.Euler(0, 0, -halfAngle) * upDir;

        Gizmos.DrawRay(origin, leftEdge);
        Gizmos.DrawRay(origin, rightEdge);

        int arcSegments = 20;
        float angleStep = coneAngle / arcSegments;
        Vector3 prevPoint = origin + Quaternion.Euler(0, 0, halfAngle) * upDir;

        for (int i = 1; i <= arcSegments; i++)
        {
            float angle = halfAngle - (i * angleStep);
            Vector3 nextPoint = origin + Quaternion.Euler(0, 0, angle) * upDir;
            Gizmos.DrawLine(prevPoint, nextPoint);
            prevPoint = nextPoint;
        }
    }
}