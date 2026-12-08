using System.Linq;
using TMPro;
using UnityEngine;

namespace ChillWithYou.TodoFocus;

internal sealed class GameUiStyle
{
    public TMP_FontAsset Font { get; private set; }
    public Material FontMaterial { get; private set; }
    public Color TextColor { get; private set; }

    public static GameUiStyle Capture()
    {
        var style = new GameUiStyle
        {
            TextColor = new Color(0.96f, 0.92f, 0.84f, 1f)
        };

        var todo = Resources.FindObjectsOfTypeAll<TodoUI>()
            .FirstOrDefault(x => x != null && x.gameObject.scene.IsValid());
        var input = todo != null ? todo.GetComponentInChildren<TMP_InputField>(true) : null;
        var text = input != null ? input.textComponent : null;
        if (text == null || text.font == null)
        {
            text = Resources.FindObjectsOfTypeAll<TMP_Text>()
                .FirstOrDefault(x =>
                    x != null &&
                    x.gameObject.scene.IsValid() &&
                    x.font != null);
        }

        if (text != null)
        {
            style.Font = text.font;
            style.FontMaterial = text.fontSharedMaterial;
            style.TextColor = text.color;
        }

        return style;
    }
}
