using System;
using UnityEngine;

/// \brief Instrukcja projektu.
public class Readme : ScriptableObject
{
    /// \brief Ikona instrukcji.
    public Texture2D icon;
    /// \brief Tytuł instrukcji.
    public string title;
    /// \brief Sekcje instrukcji.
    public Section[] sections;
    /// \brief Stan wczytania układu.
    public bool loadedLayout;

    /// \brief Sekcja instrukcji.
    [Serializable]
    public class Section
    {
        /// \brief Nagłówek sekcji.
        public string heading;
        /// \brief Treść sekcji.
        public string text;
        /// \brief Tekst odsyłacza.
        public string linkText;
        /// \brief Adres odsyłacza.
        public string url;
    }
}
