#if UNITY_EDITOR
/// <summary>
/// Escala de píxel global de todos los constructores (tiles, personajes, fondos).
/// Un píxel del arte mide PixelScale/100 unidades de mundo (los sprites se importan a 100 píxeles por unidad).
/// Un único valor garantiza que tiles, personajes y fondos tengan siempre el mismo tamaño de píxel.
/// Si lo cambias, vuelve a ejecutar los menús de Tools > Dusk ... para regenerar prefabs, paletas y escenas.
/// </summary>
public static class DuskScale
{
    public const float PixelScale = 5.1113f;
}
#endif
