using Godot;
using System;

namespace FishingThemedRoguelite.UI;

public partial class HeartBar : HBoxContainer
{
    [Export] private Texture2D _heartFull;
    [Export] private Texture2D _heartHalf;
    [Export] private Texture2D _heartEmpty;

    public void UpdateHealth(int value)
    {
        for (int i = 0; i < GetChildCount(); i++)
        {
            if (value > i * 2 + 1)
            {
                ((TextureRect)GetChild(i)).Texture = _heartFull;
            }
            else if (value > i * 2)
            {
                ((TextureRect)GetChild(i)).Texture = _heartHalf;
            }
            else
            {
                ((TextureRect)GetChild(i)).Texture = _heartEmpty;
            }
        }
    }
}
