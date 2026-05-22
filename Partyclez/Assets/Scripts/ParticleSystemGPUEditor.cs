using UnityEditor;
using UnityEngine;

//Refs:
//https://docs.unity3d.com/540/Documentation/Manual/editor-CustomEditors.html
//https://docs.unity3d.com/530/Documentation/ScriptReference/Editor.html
//https://docs.unity3d.com/ScriptReference/SerializedProperty.html
//https://docs.unity3d.com/6000.0/Documentation/ScriptReference/EditorGUILayout.Foldout.html
//https://docs.unity3d.com/ScriptReference/CanEditMultipleObjects.html

[CustomEditor(typeof(ParticleSystemGPU))]
[CanEditMultipleObjects]
public class ParticleSystemGPUEditor : Editor
{

    SerializedProperty particleSpawnProp;
    SerializedProperty presetProp;

    bool showPreset = true;
    bool showAppearance = false;
    bool showLifetime = false;
    bool showEmission = false;
    bool showDirection = false;
    bool showForces = false;

    Editor presetEditor;
    Editor appearanceEditor;
    Editor lifetimeEditor;
    Editor emissionEditor;
    Editor directionEditor;
    Editor forcesEditor;

    private void OnEnable()
    {
        particleSpawnProp = serializedObject.FindProperty("particleSpawn");
        presetProp = serializedObject.FindProperty("preset");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        EditorGUILayout.PropertyField(particleSpawnProp);
        EditorGUILayout.PropertyField(presetProp);

        ParticleSystemGPU system = (ParticleSystemGPU)target;
        ParticleSystemPreset preset = presetProp.objectReferenceValue as ParticleSystemPreset;

        if (preset != null)
        {
            EditorGUILayout.Space(10);

            showPreset = EditorGUILayout.Foldout(showPreset, "Preset Settings", true);
            if (showPreset)
            {
                DrawCachedEditor(preset, ref presetEditor);
            }

            EditorGUILayout.Space(5);

            DrawModuleFoldout("Appearance Module", preset.appearanceModule, ref showAppearance, ref appearanceEditor);
            DrawModuleFoldout("Lifetime Module", preset.lifetimeModule, ref showLifetime, ref lifetimeEditor);
            DrawModuleFoldout("Emission Module", preset.emissionModule, ref showEmission, ref emissionEditor);
            DrawModuleFoldout("Direction Module", preset.directionModule, ref showDirection, ref directionEditor);
            DrawModuleFoldout("Forces Module", preset.forcesModule, ref showForces, ref forcesEditor);
        }

        serializedObject.ApplyModifiedProperties();
    }

    void DrawModuleFoldout(string title, ScriptableObject module, ref bool foldout, ref Editor cachedEditor)
    {
        if (module == null)
        {
            EditorGUILayout.HelpBox($"{title} is not assigned.", MessageType.Warning);
            return;
        }

        foldout = EditorGUILayout.Foldout(foldout, title, true);

        if (foldout)
        {
            EditorGUI.indentLevel++;
            DrawCachedEditor(module, ref cachedEditor);
            EditorGUI.indentLevel--;
        }
    }

    void DrawCachedEditor(Object targetObject, ref Editor cachedEditor)
    {
        if (cachedEditor == null || cachedEditor.target != targetObject)
        {
            CreateCachedEditor(targetObject, null, ref cachedEditor);
        }

        cachedEditor.OnInspectorGUI();
    }

    private void OnDisable()
    {
        DestroyImmediate(presetEditor);
        DestroyImmediate(appearanceEditor);
        DestroyImmediate(lifetimeEditor);
        DestroyImmediate(emissionEditor);
        DestroyImmediate(directionEditor);
        DestroyImmediate(forcesEditor);
    }
}