using UnityEngine;

public class SpritePreviewAttribute : PropertyAttribute
{
    public readonly float Size;

    public SpritePreviewAttribute(float size = 64f)
    {
        Size = size;
    }
}
