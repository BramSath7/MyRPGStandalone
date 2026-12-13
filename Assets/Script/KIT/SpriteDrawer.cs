#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(SpritePreviewAttribute))]
public class SpritePreviewDrawer : PropertyDrawer
{
    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        if (property.propertyType == SerializedPropertyType.ObjectReference)
        {
            var preview = (SpritePreviewAttribute)attribute;
            return Mathf.Max(preview.Size, EditorGUIUtility.singleLineHeight);
        }

        return base.GetPropertyHeight(property, label);
    }

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        if (property.propertyType != SerializedPropertyType.ObjectReference)
        {
            EditorGUI.PropertyField(position, property, label);
            return;
        }

        var preview = (SpritePreviewAttribute)attribute;

        EditorGUI.BeginProperty(position, label, property);

        Rect labelRect = new Rect(position.x, position.y, EditorGUIUtility.labelWidth, EditorGUIUtility.singleLineHeight);
        EditorGUI.LabelField(labelRect, label);

        Rect boxRect = new Rect(
            position.x + EditorGUIUtility.labelWidth,
            position.y,
            preview.Size,
            preview.Size
        );

        property.objectReferenceValue = EditorGUI.ObjectField(
            boxRect,
            property.objectReferenceValue,
            typeof(Sprite),
            false
        );

        EditorGUI.EndProperty();
    }
}
#endif
