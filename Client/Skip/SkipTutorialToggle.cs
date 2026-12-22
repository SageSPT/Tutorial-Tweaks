using System;
using EFT;
using EFT.UI;
using SPTushonka.Common.Http;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TutorialTweaks.Client;

internal static class SkipTutorialToggle
{
    private const string LabelName = "TutorialTweaksLabel";

    private static IntPtr _creation;
    private static bool _skip;

    public static void Show(HeadSelectionState screen)
    {
        if (_creation != screen._profileData.Pointer)
        {
            _creation = screen._profileData.Pointer;
            _skip = false;
        }

        Transform host = screen.transform.Find("LeftPanel/SkipTutorial");
        bool available = Send(_skip);
        host.gameObject.SetActive(available);
        if (!available)
        {
            return;
        }

        Toggle toggle = host.GetComponent<Toggle>();
        toggle.SetIsOnWithoutNotify(_skip);
        if (host.Find(LabelName) == null)
        {
            SetImage(host.Find("Background"), "checkbox.png", 24f).anchoredPosition = new Vector2(12f, -10f);
            SetImage(host.Find("Background/Checkmark"), "checkmark.png", 17f);
            AddLabel(host, screen._nicknameField._statusLabel);
            toggle.onValueChanged.AddListener((Action<bool>)(skip => Send(skip)));
        }
    }

    private static bool Send(bool skip)
    {
        _skip = skip;
        try
        {
            string answer = RequestHandler.PostJson("/tutorialtweaks/skip", skip ? "{\"skip\":true}" : "{\"skip\":false}");
            if (answer?.Contains("\"ok\":true") == true)
            {
                return true;
            }

            Plugin.Log.LogError("the server did not accept the skip choice, is the server half of the mod installed? It answered: " + answer);
        }
        catch (Exception error)
        {
            Plugin.Log.LogError("sending the skip choice failed: " + error);
        }

        return false;
    }

    private static RectTransform SetImage(Transform target, string texture, float size)
    {
        Image image = target.GetComponent<Image>();
        image.sprite = Textures.Load(texture);
        image.type = Image.Type.Simple;
        image.color = Color.white;
        image.rectTransform.sizeDelta = new Vector2(size, size);
        return image.rectTransform;
    }

    private static void AddLabel(Transform host, TMP_Text style)
    {
        host.Find("Label").gameObject.SetActive(false);
        TMP_Text label = UnityEngine.Object.Instantiate(style.gameObject, host, false).GetComponent<TMP_Text>();
        label.name = LabelName;
        label.text = LocalizationExtensions.Localized("Tutorial/SkipTutorialMessage", (string)null);
        label.color = new Color32(195, 197, 178, 255);
        label.enableAutoSizing = false;
        label.fontSize = 18f;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Overflow;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.raycastTarget = true;

        RectTransform rect = label.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(32f, 0f);
        rect.sizeDelta = new Vector2(220f, 24f);
        label.gameObject.SetActive(true);
    }
}
