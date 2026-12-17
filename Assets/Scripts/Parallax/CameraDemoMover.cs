using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Mueve la cámara con A/D o las flechas para probar el parallax sin jugador.</summary>
public class CameraDemoMover : MonoBehaviour
{
    public float speed = 5f;

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;
        float dir = 0f;
        if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) dir += 1f;
        if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) dir -= 1f;
        transform.position += Vector3.right * (dir * speed * Time.deltaTime);
    }
}
