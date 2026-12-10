using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace VRScavengerHunt
{
    // Applies blend/ZWrite/queue state for the selected Surface Type.
    public class ComplexLitExtendedGUI : ShaderGUI
    {
        public override void OnGUI(MaterialEditor editor, MaterialProperty[] properties)
        {
            MaterialProperty P(string n) => FindProperty(n, properties);
            void Section(string title)
            {
                EditorGUILayout.Space(6);
                EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
            }

            EditorGUI.BeginChangeCheck();

            Section("Surface");
            var surface = P("_Surface");
            editor.ShaderProperty(surface, "Surface Type");
            editor.ShaderProperty(P("_Cull"), "Render Face");
            if (surface.floatValue > 0.5f && surface.floatValue < 1.5f)
                editor.ShaderProperty(P("_Cutoff"), "Alpha Cutoff");
            if (surface.floatValue > 0.5f)
                editor.ShaderProperty(P("_Transparency"), "Transparency");

            Section("Base");
            editor.TexturePropertySingleLine(new GUIContent("Map (A = alpha)"), P("_BaseMap"));
            editor.ShaderProperty(P("_BaseColor"), "Color");
            editor.TextureScaleOffsetProperty(P("_BaseMap"));

            Section("Metallic");
            editor.TexturePropertySingleLine(new GUIContent("Map (R)"), P("_MetallicMap"));
            editor.ShaderProperty(P("_Metallic"), "Strength");

            Section("Smoothness / Roughness");
            editor.ShaderProperty(P("_UseRoughness"), "Use Roughness");
            editor.TexturePropertySingleLine(new GUIContent("Map (R)"), P("_SmoothnessMap"));
            editor.ShaderProperty(P("_Smoothness"), "Value");

            Section("Normal");
            editor.TexturePropertySingleLine(new GUIContent("Map"), P("_BumpMap"));
            editor.ShaderProperty(P("_BumpScale"), "Strength");

            Section("Height");
            editor.TexturePropertySingleLine(new GUIContent("Map (R)"), P("_ParallaxMap"));
            editor.ShaderProperty(P("_Parallax"), "Scale");

            Section("Occlusion");
            editor.TexturePropertySingleLine(new GUIContent("Map (R)"), P("_OcclusionMap"));
            editor.ShaderProperty(P("_OcclusionStrength"), "Strength");

            Section("Emission");
            editor.TexturePropertySingleLine(new GUIContent("Map"), P("_EmissionMap"));
            editor.ShaderProperty(P("_EmissionColor"), "Color");
            editor.LightmapEmissionFlagsProperty(0, true);

            Section("Advanced");
            editor.EnableInstancingField();

            if (EditorGUI.EndChangeCheck())
            {
                foreach (Object target in editor.targets)
                    Apply((Material)target);
            }
        }

        public override void AssignNewShaderToMaterial(Material material, Shader oldShader, Shader newShader)
        {
            base.AssignNewShaderToMaterial(material, oldShader, newShader);
            Apply(material);
        }

        static void Apply(Material m)
        {
            SetKeyword(m, "_METALLICMAP", m.GetTexture("_MetallicMap") != null);
            SetKeyword(m, "_SMOOTHNESSMAP", m.GetTexture("_SmoothnessMap") != null);
            SetKeyword(m, "_NORMALMAP", m.GetTexture("_BumpMap") != null);
            SetKeyword(m, "_PARALLAXMAP", m.GetTexture("_ParallaxMap") != null && m.GetFloat("_Parallax") > 0f);
            SetKeyword(m, "_OCCLUSIONMAP", m.GetTexture("_OcclusionMap") != null);
            SetKeyword(m, "_EMISSIONMAP", m.GetTexture("_EmissionMap") != null);

            if (m.globalIlluminationFlags == MaterialGlobalIlluminationFlags.EmissiveIsBlack &&
                m.GetColor("_EmissionColor").maxColorComponent > 0f)
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            MaterialEditor.FixupEmissiveFlag(m);

            int surface = (int)m.GetFloat("_Surface");
            switch (surface)
            {
                case 2: // Transparent
                    m.SetOverrideTag("RenderType", "Transparent");
                    m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                    m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                    m.SetFloat("_ZWrite", 0);
                    m.renderQueue = (int)RenderQueue.Transparent;
                    break;
                case 1: // Cutout
                    m.SetOverrideTag("RenderType", "TransparentCutout");
                    m.SetFloat("_SrcBlend", (float)BlendMode.One);
                    m.SetFloat("_DstBlend", (float)BlendMode.Zero);
                    m.SetFloat("_ZWrite", 1);
                    m.renderQueue = (int)RenderQueue.AlphaTest;
                    break;
                default: // Opaque
                    m.SetOverrideTag("RenderType", "Opaque");
                    m.SetFloat("_SrcBlend", (float)BlendMode.One);
                    m.SetFloat("_DstBlend", (float)BlendMode.Zero);
                    m.SetFloat("_ZWrite", 1);
                    m.renderQueue = (int)RenderQueue.Geometry;
                    break;
            }
        }

        static void SetKeyword(Material m, string keyword, bool on)
        {
            if (on) m.EnableKeyword(keyword);
            else m.DisableKeyword(keyword);
        }
    }
}
