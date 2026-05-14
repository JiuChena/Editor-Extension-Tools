using UnityEngine;
using UnityEngine.Events;
using Color = System.Drawing.Color;

public class OptionInformation
{
    public UnityAction action;
    public Sprite sprite;
    public string text;
    public Color color;

    public OptionInformation()
    {
        text = "";
        color = Color.White;
    }
}
