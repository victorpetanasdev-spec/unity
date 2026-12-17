using UnityEngine;

/// <summary>Cámara que sigue suavemente al jugador. Se ejecuta antes que el parallax.</summary>
[DefaultExecutionOrder(-100)]
public class CameraFollow2D : MonoBehaviour
{
    public Transform target;
    public float smoothTime = 0.15f;
    public Vector2 offset = new Vector2(0f, 1.5f);

    Vector3 velocity;

    void LateUpdate()
    {
        if (target == null)
        {
            var p = PlayerController2D.Instance;
            if (p == null) return;
            target = p.transform;
        }
        var desired = new Vector3(target.position.x + offset.x, target.position.y + offset.y, transform.position.z);
        transform.position = Vector3.SmoothDamp(transform.position, desired, ref velocity, smoothTime);
    }
}
