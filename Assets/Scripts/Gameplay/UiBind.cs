using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// Помощники для «умного» подключения к готовому дизайну: находят нужные тексты внутри карточки
/// по их содержимому (число, слово «День», скобки и т. д.), а не по порядку или названиям.
public static class UiBind
{
    // Все TMP-тексты внутри объекта, в порядке иерархии (включая выключенные)
    public static List<TMP_Text> Texts(Transform root)
    {
        var list = new List<TMP_Text>();
        if (root != null) root.GetComponentsInChildren<TMP_Text>(true, list);
        return list;
    }

    public static string Clean(TMP_Text text)
    {
        return text != null && text.text != null ? text.text.Trim() : "";
    }

    // Строка состоит только из цифр (и пробелов, точек, запятых): «4», «15067», «12 490»
    public static bool IsNumber(string s)
    {
        if (string.IsNullOrEmpty(s)) return false;

        foreach (char c in s)
            if (!char.IsDigit(c) && c != ' ' && c != ',' && c != '.') return false;
        return true;
    }

    public static void SetText(TMP_Text text, string value)
    {
        if (text != null && text.text != value) text.text = value;
    }
}
