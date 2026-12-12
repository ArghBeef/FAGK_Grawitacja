using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using System;
using System.IO;
using System.Reflection;

/// \brief Edytor instrukcji projektu.
[CustomEditor(typeof(Readme))]
[InitializeOnLoad]
public class ReadmeEditor : Editor
{
    /// \brief Klucz stanu instrukcji.
    static string s_ShowedReadmeSessionStateName = "ReadmeEditor.showedReadme";
    
    /// \brief Katalog instrukcji.
    static string s_ReadmeSourceDirectory = "Assets/TutorialInfo";

    /// \brief Odstęp w edytorze.
    const float k_Space = 16f;

    /// \brief Planuje pokazanie instrukcji.
    static ReadmeEditor()
    {
        EditorApplication.delayCall += SelectReadmeAutomatically;
    }

    /// \brief Usuwa pliki instrukcji.
    static void RemoveTutorial()
    {
        if (EditorUtility.DisplayDialog("Remove Readme Assets",
            
            $"All contents under {s_ReadmeSourceDirectory} will be removed, are you sure you want to proceed?",
            "Proceed",
            "Cancel"))
        {
            if (Directory.Exists(s_ReadmeSourceDirectory))
            {
                FileUtil.DeleteFileOrDirectory(s_ReadmeSourceDirectory);
                FileUtil.DeleteFileOrDirectory(s_ReadmeSourceDirectory + ".meta");
            }
            else
            {
                Debug.Log($"Could not find the Readme folder at {s_ReadmeSourceDirectory}");
            }

            // Zasób instrukcji.
            var readmeAsset = SelectReadme();
            if (readmeAsset != null)
            {
                // Ścieżka do zasobu.
                var path = AssetDatabase.GetAssetPath(readmeAsset);
                FileUtil.DeleteFileOrDirectory(path + ".meta");
                FileUtil.DeleteFileOrDirectory(path);
            }

            AssetDatabase.Refresh();
        }
    }

    /// \brief Otwiera instrukcję projektu.
    static void SelectReadmeAutomatically()
    {
        if (!SessionState.GetBool(s_ShowedReadmeSessionStateName, false))
        {
            // Dane instrukcji.
            var readme = SelectReadme();
            SessionState.SetBool(s_ShowedReadmeSessionStateName, true);

            if (readme && !readme.loadedLayout)
            {
                LoadLayout();
                readme.loadedLayout = true;
            }
        }
    }

    /// \brief Wczytuje układ edytora.
    static void LoadLayout()
    {
        // Zestaw edytora Unity.
        var assembly = typeof(EditorApplication).Assembly;
        // Typ układu edytora.
        var windowLayoutType = assembly.GetType("UnityEditor.WindowLayout", true);
        // Metoda wczytywania układu.
        var method = windowLayoutType.GetMethod("LoadWindowLayout", BindingFlags.Public | BindingFlags.Static);
        method.Invoke(null, new object[] { Path.Combine(Application.dataPath, "TutorialInfo/Layout.wlt"), false });
    }

    /// \brief Wybiera zasób instrukcji.
    /// \return Zasób instrukcji.
    static Readme SelectReadme()
    {
        // Identyfikatory zasobów instrukcji.
        var ids = AssetDatabase.FindAssets("Readme t:Readme");
        if (ids.Length == 1)
        {
            // Odczytany zasób instrukcji.
            var readmeObject = AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GUIDToAssetPath(ids[0]));

            Selection.objects = new UnityEngine.Object[] { readmeObject };

            return (Readme)readmeObject;
        }
        else
        {
            Debug.Log("Couldn't find a readme");
            return null;
        }
    }

    /// \brief Rysuje nagłówek instrukcji.
    protected override void OnHeaderGUI()
    {
        // Dane instrukcji.
        var readme = (Readme)target;
        Init();

        // Szerokość ikony.
        var iconWidth = Mathf.Min(EditorGUIUtility.currentViewWidth / 3f - 20f, 128f);

        GUILayout.BeginHorizontal("In BigTitle");
        {
            if (readme.icon != null)
            {
                GUILayout.Space(k_Space);
                GUILayout.Label(readme.icon, GUILayout.Width(iconWidth), GUILayout.Height(iconWidth));
            }
            GUILayout.Space(k_Space);
            GUILayout.BeginVertical();
            {

                GUILayout.FlexibleSpace();
                GUILayout.Label(readme.title, TitleStyle);
                GUILayout.FlexibleSpace();
            }
            GUILayout.EndVertical();
            GUILayout.FlexibleSpace();
        }
        GUILayout.EndHorizontal();
    }

    /// \brief Rysuje treść instrukcji.
    public override void OnInspectorGUI()
    {
        // Dane instrukcji.
        var readme = (Readme)target;
        Init();

        // Bieżąca sekcja.
        foreach (var section in readme.sections)
        {
            if (!string.IsNullOrEmpty(section.heading))
            {
                GUILayout.Label(section.heading, HeadingStyle);
            }

            if (!string.IsNullOrEmpty(section.text))
            {
                GUILayout.Label(section.text, BodyStyle);
            }

            if (!string.IsNullOrEmpty(section.linkText))
            {
                if (LinkLabel(new GUIContent(section.linkText)))
                {
                    Application.OpenURL(section.url);
                }
            }

            GUILayout.Space(k_Space);
        }

        if (GUILayout.Button("Remove Readme Assets", ButtonStyle))
        {
            RemoveTutorial();
        }
    }

    /// \brief Gotowość stylów.
    bool m_Initialized;

    /// \brief Styl odsyłaczy.
    GUIStyle LinkStyle
    {
        get { return m_LinkStyle; }
    }

    /// \brief Zapisany styl odsyłaczy.
    [SerializeField]
    GUIStyle m_LinkStyle;

    /// \brief Styl tytułu.
    GUIStyle TitleStyle
    {
        get { return m_TitleStyle; }
    }

    /// \brief Zapisany styl tytułu.
    [SerializeField]
    GUIStyle m_TitleStyle;

    /// \brief Styl nagłówka.
    GUIStyle HeadingStyle
    {
        get { return m_HeadingStyle; }
    }

    /// \brief Zapisany styl nagłówka.
    [SerializeField]
    GUIStyle m_HeadingStyle;

    /// \brief Styl treści.
    GUIStyle BodyStyle
    {
        get { return m_BodyStyle; }
    }

    /// \brief Zapisany styl treści.
    [SerializeField]
    GUIStyle m_BodyStyle;

    /// \brief Styl przycisku.
    GUIStyle ButtonStyle
    {
        get { return m_ButtonStyle; }
    }

    /// \brief Zapisany styl przycisku.
    [SerializeField]
    GUIStyle m_ButtonStyle;

    /// \brief Inicjuje style edytora.
    void Init()
    {
        if (m_Initialized)
            return;
        m_BodyStyle = new GUIStyle(EditorStyles.label);
        m_BodyStyle.wordWrap = true;
        m_BodyStyle.fontSize = 14;
        m_BodyStyle.richText = true;

        m_TitleStyle = new GUIStyle(m_BodyStyle);
        m_TitleStyle.fontSize = 26;

        m_HeadingStyle = new GUIStyle(m_BodyStyle);
        m_HeadingStyle.fontStyle = FontStyle.Bold;
        m_HeadingStyle.fontSize = 18;

        m_LinkStyle = new GUIStyle(m_BodyStyle);
        m_LinkStyle.wordWrap = false;

        // Kolor pasuje do obu motywów.
        m_LinkStyle.normal.textColor = new Color(0x00 / 255f, 0x78 / 255f, 0xDA / 255f, 1f);
        m_LinkStyle.stretchWidth = false;

        m_ButtonStyle = new GUIStyle(EditorStyles.miniButton);
        m_ButtonStyle.fontStyle = FontStyle.Bold;

        m_Initialized = true;
    }

    /// \brief Rysuje odsyłacz.
    /// \param label Treść odsyłacza.
    /// \param options Opcje układu.
    /// \return Stan kliknięcia.
    bool LinkLabel(GUIContent label, params GUILayoutOption[] options)
    {
        // Obszar odsyłacza.
        var position = GUILayoutUtility.GetRect(label, LinkStyle, options);

        Handles.BeginGUI();
        Handles.color = LinkStyle.normal.textColor;
        Handles.DrawLine(new Vector3(position.xMin, position.yMax), new Vector3(position.xMax, position.yMax));
        Handles.color = Color.white;
        Handles.EndGUI();

        EditorGUIUtility.AddCursorRect(position, MouseCursor.Link);

        return GUI.Button(position, label, LinkStyle);
    }
}
