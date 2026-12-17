using UnityEngine;

/// <summary>
/// Gira el sprite hacia izquierda/derecha. Cada pack de arte dibuja a sus personajes mirando a un lado
/// distinto, por eso se indica hacia dónde mira el sprite original. Al voltear también se invierte el
/// desplazamiento horizontal del sprite para que el personaje no "salte" respecto a su collider.
/// </summary>
public class SpriteFacing2D : MonoBehaviour
{
    public SpriteRenderer sprite;
    public bool spriteFacesRight = true;
    [Tooltip("Posición X local del sprite cuando mira en su dirección original.")]
    public float baseOffsetX;

    public int Dir { get; private set; } = 1;

    /// <param name="dir">+1 = mirar a la derecha, -1 = a la izquierda.</param>
    public void SetFacing(int dir)
    {
        if (dir == 0 || sprite == null) return;
        Dir = dir;
        bool flipped = spriteFacesRight ? dir < 0 : dir > 0;
        sprite.flipX = flipped;
        var p = sprite.transform.localPosition;
        p.x = flipped ? -baseOffsetX : baseOffsetX;
        sprite.transform.localPosition = p;
    }
}
