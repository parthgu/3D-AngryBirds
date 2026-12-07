using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>One level on the level list: its number, name, stars and whether it is open yet.</summary>
public class LevelCardView : MonoBehaviour
{
    [SerializeField] Button button;
    [SerializeField] Image background;
    [SerializeField] TextMeshProUGUI numberText;
    [SerializeField] TextMeshProUGUI nameText;
    [SerializeField] Image[] stars;
    [SerializeField] GameObject starsRow;
    [SerializeField] GameObject lockIcon;

    public Button Button { get { return button; } }

    public void Set(int number, string levelName, int starCount, bool unlocked, bool current, Action onClick)
    {
        numberText.text = number.ToString();
        nameText.text = levelName.ToUpperInvariant();
        numberText.color = unlocked ? Palette.Text : Palette.WithAlpha(Palette.TextDim, 0.5f);
        nameText.color = unlocked ? Palette.TextDim : Palette.WithAlpha(Palette.TextDim, 0.45f);
        background.color = current && unlocked ? Palette.PanelLight : Palette.Panel;
        lockIcon.SetActive(!unlocked);
        starsRow.SetActive(unlocked);
        for (int i = 0; i < stars.Length; i++)
            stars[i].color = i < starCount ? Palette.Accent : Palette.WithAlpha(Palette.Ink, 0.55f);
        button.interactable = unlocked;
        button.onClick.RemoveAllListeners();
        if (unlocked) button.onClick.AddListener(() => onClick());
    }
}
