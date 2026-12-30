using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static CubeRift.DisplayModes;

namespace CubeRift
{
    public sealed partial class SettingsPanelController
    {
        private const double PreviewSeconds = 15;
        private readonly DisplayModes modes = new DisplayModes();
        private Vector2Int shownSize, selectedSize, previousSize, previewActualSize;
        private FullScreenMode previousMode;
        private int pageIndex, lastSecond, previewFrame;
        private bool? appliedFullscreen;
        private double previewStarted;
        private bool previewing, returning;
        private double returnStarted, scrollReady;
        private bool DisplayOpen => displayPage != null &&
            (displayPage.gameObject.activeSelf || customDialog.gameObject.activeSelf || previewing);
        private int PageCount => (modes.Entries.Count + PageSize - 1) / PageSize;

        // Unrelated changes (notably dragging a volume slider) must never resize a window.
        private void ApplyWindowMode(GameSettingsSnapshot settings)
        {
            bool fullscreen = settings.Fullscreen && !GameSettings.IsQaIsolated;
            if (appliedFullscreen == fullscreen) return;
            appliedFullscreen = fullscreen;
            var mode = fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            var size = settings.Resolution;
            if (size != default)
            {
                modes.Read(settings);
                if (modes.Fits(size))
                {
                    if (Screen.fullScreen != fullscreen || Current != size)
                        Screen.SetResolution(size.x, size.y, mode);
                    return;
                }
            }
            if (Screen.fullScreen != fullscreen) Screen.fullScreenMode = mode;
        }

        private void RefreshDisplaySize()
        {
            if (resolutionLabel == null) return;
            shownSize = Current;
            resolutionLabel.text = Pixels(shownSize);
        }

        private static void Focus(Selectable control)
        {
            if (EventSystem.current == null) return;
            EventSystem.current.SetSelectedGameObject(control != null ? control.gameObject : null);
        }

        private void OpenDisplayPage()
        {
            SetResetState(false);
            card.gameObject.SetActive(false);
            displayPage.gameObject.SetActive(true);
            ReloadSizes(Current);
        }

        private void CloseDisplayPage()
        {
            CancelDisplayPreview();
            displayPage.gameObject.SetActive(false);
            customDialog.gameObject.SetActive(false);
            previewDialog.gameObject.SetActive(false);
            card.gameObject.SetActive(true);
            RefreshDisplaySize();
            Focus(resolutionButton);
        }

        private void BackFromDisplay()
        {
            if (previewing) FinishPreview(false);
            else if (customDialog.gameObject.activeSelf) CloseCustom();
            else CloseDisplayPage();
        }

        private void ReloadSizes(Vector2Int selected, string notice = null)
        {
            modes.Read(GameSettings.Current);
            selectedSize = Current;
            int index = 0;
            for (int i=0; i<modes.Entries.Count; ++i)
            {
                if (modes.Entries[i] != selected) continue;
                selectedSize = selected;
                index = i;
                break;
            }
            pageIndex = index / PageSize;
            RefreshDisplaySize();
            DrawSizes(notice);
            Focus(sizeRows[index % PageSize].button);
        }

        private void DrawSizes(string notice = null)
        {
            displayInfo.text = Localization.T(Screen.fullScreen ? "settings.fullscreen" : "display.window") +
                "    /    " + Localization.T("display.current") + "   " + Pixels(Current);
            for (int i=0; i<PageSize; ++i)
            {
                var row = sizeRows[i];
                int index = pageIndex * PageSize + i;
                row.button.gameObject.SetActive(index < modes.Entries.Count);
                if (index >= modes.Entries.Count) continue;
                var size = modes.Entries[index];
                bool chosen = size == selectedSize;
                row.strip.gameObject.SetActive(chosen);
                row.pixels.text = Pixels(size);
                row.pixels.color = chosen ? Mint : Color.white;
                row.aspect.text = Aspect(size);
                row.tag.text = size == Current ? Localization.T("display.current") :
                    modes.IsCustom(size) ? Localization.T("display.custom") :
                    size == modes.Desktop ? Localization.T("display.monitor") : "";
                row.tag.color = size == Current ? Gold : Mist;
                Colors(row.button, chosen ? new Color32(27,65,75,255) : Plate,
                    chosen ? new Color32(35,81,91,255) : Track, Ink);
            }
            bool paged = PageCount > 1;
            previousPage.gameObject.SetActive(paged);
            nextPage.gameObject.SetActive(paged);
            pageLabel.text = paged ? $"{pageIndex+1}  /  {PageCount}" : "";
            removeSize.gameObject.SetActive(modes.IsCustom(selectedSize));
            chosenLabel.text = Localization.T("display.selected") + "    " + Pixels(selectedSize);
            applySize.interactable = selectedSize != Current && modes.Fits(selectedSize) && !returning;
            applySize.GetComponentInChildren<TMP_Text>(true).color = applySize.interactable ? Ink : Mist;
            applySize.colors = WithDisabledBackground(applySize.colors);
            sizeHint.text = notice ?? Localization.T("display.note");
            sizeHint.color = notice == null ? Mist : Gold;
        }

        private static ColorBlock WithDisabledBackground(ColorBlock colors)
        {
            colors.disabledColor = Plate;
            return colors;
        }

        private void SelectSize(int slot)
        {
            int index = pageIndex * PageSize + slot;
            if (index >= modes.Entries.Count || returning) return;
            selectedSize = modes.Entries[index];
            DrawSizes();
        }

        private void TurnPage(int direction)
        {
            if (PageCount <= 1 || returning) return;
            pageIndex = (pageIndex + direction + PageCount) % PageCount;
            DrawSizes();
            Focus(sizeRows[0].button);
        }

        private void OpenCustom()
        {
            if (returning) return;
            widthField.SetTextWithoutNotify(selectedSize.x.ToString());
            heightField.SetTextWithoutNotify(selectedSize.y.ToString());
            ResetInputHint();
            displayPage.gameObject.SetActive(false);
            customDialog.gameObject.SetActive(true);
            Focus(widthField);
            widthField.ActivateInputField();
        }

        private void ResetInputHint()
        {
            inputHint.color = Mist;
            inputHint.text = Localization.T("display.range", Pixels(modes.Maximum));
        }

        private void CloseCustom()
        {
            customDialog.gameObject.SetActive(false);
            displayPage.gameObject.SetActive(true);
            Focus(addCustom);
        }

        private void AddSize()
        {
            int.TryParse(widthField.text, out int width);
            int.TryParse(heightField.text, out int height);
            var size = new Vector2Int(width, height);
            if (!modes.Fits(size))
            {
                inputHint.text = Localization.T("display.invalid", Pixels(modes.Maximum));
                inputHint.color = Gold;
                var field = width < 640 || width > modes.Maximum.x ? widthField : heightField;
                Focus(field);
                field.ActivateInputField();
                return;
            }
            bool exists = modes.IsSupported(size) || modes.IsCustom(size);
            if (!exists) GameSettings.SaveCustomSize(size, true);
            CloseCustom();
            ReloadSizes(size, exists ? Localization.T("display.exists") : null);
            if (applySize.interactable) Focus(applySize);
        }

        private void RemoveSelected()
        {
            if (returning) return;
            GameSettings.SaveCustomSize(selectedSize, false);
            ReloadSizes(Current);
        }

        private void PreviewSize()
        {
            if (previewing || returning || selectedSize == Current || !modes.Fits(selectedSize)) return;
            previousSize = Current;
            previousMode = Screen.fullScreenMode;
            previewing = true;
            previewStarted = Time.realtimeSinceStartupAsDouble;
            previewFrame = Time.frameCount;
            previewActualSize = default;
            lastSecond = -1;
            displayPage.gameObject.SetActive(false);
            previewDialog.gameObject.SetActive(true);
            previewSize.text = Pixels(previousSize) + "   >   " + Pixels(selectedSize);
            previewActual.text = "";
            confirmSize.interactable = false;
            Focus(null);
            Screen.SetResolution(selectedSize.x, selectedSize.y, previousMode);
            UpdatePreview();
        }

        private void UpdatePreview()
        {
            double elapsed = Time.realtimeSinceStartupAsDouble - previewStarted;
            if (elapsed >= PreviewSeconds) { FinishPreview(false); return; }
            int seconds = (int)Math.Ceiling(PreviewSeconds - elapsed);
            if (seconds != lastSecond)
            {
                lastSecond = seconds;
                previewTime.text = Localization.T("display.timeout", seconds);
            }
            countdown.localScale = new Vector3(1f - (float)(elapsed / PreviewSeconds),1,1);
            // SetResolution takes effect at the end of the frame. The OS may clamp
            // the requested size to its work area, especially on high-DPI screens.
            if (Time.frameCount <= previewFrame + 1 || elapsed < .2) return;
            var actual = Current;
            if (actual == previousSize || !GameSettings.ValidSize(actual))
            {
                confirmSize.interactable = false;
                if (elapsed > 2) FinishPreview(false, Localization.T("display.unavailable"));
                return;
            }
            if (actual != previewActualSize)
            {
                previewActualSize = actual;
                previewActual.text = Localization.T("display.actual", Pixels(actual));
                previewActual.color = actual == selectedSize ? Mist : Gold;
            }
            if (!confirmSize.interactable)
            {
                confirmSize.interactable = true;
                Focus(confirmSize);
            }
        }

        private void CancelDisplayPreview()
        {
            if (!previewing) return;
            previewing = false;
            Screen.SetResolution(previousSize.x, previousSize.y, previousMode);
        }

        private void FinishPreview(bool keep, string notice = null)
        {
            if (!previewing) return;
            if (keep && Time.realtimeSinceStartupAsDouble - previewStarted >= PreviewSeconds) keep = false;
            if (keep)
            {
                if (!confirmSize.interactable || Current != previewActualSize) return;
                previewing = false;
                GameSettings.ConfirmResolution(previewActualSize);
            }
            else
            {
                CancelDisplayPreview();
                returning = Current != previousSize;
                returnStarted = Time.realtimeSinceStartupAsDouble;
            }
            previewDialog.gameObject.SetActive(false);
            displayPage.gameObject.SetActive(true);
            ReloadSizes(keep ? Current : previousSize, notice);
        }

        private void UpdateDisplayPage()
        {
            if (previewing) { UpdatePreview(); return; }
            if (returning && (Current == previousSize || Time.realtimeSinceStartupAsDouble - returnStarted > 2))
            {
                returning = false;
                if (displayPage.gameObject.activeSelf) ReloadSizes(Current);
            }
            if (shownSize != Current)
            {
                RefreshDisplaySize();
                if (displayPage.gameObject.activeSelf && !returning) ReloadSizes(Current);
            }
            var keyboard = Keyboard.current;
            if (customDialog.gameObject.activeSelf)
            {
                if (keyboard != null && keyboard.tabKey.wasPressedThisFrame)
                {
                    var next = widthField.isFocused ? heightField : widthField;
                    Focus(next);
                    next.ActivateInputField();
                }
                return;
            }
            if (!displayPage.gameObject.activeSelf || PageCount <= 1) return;
            if (keyboard != null && keyboard.pageDownKey.wasPressedThisFrame) TurnPage(1);
            else if (keyboard != null && keyboard.pageUpKey.wasPressedThisFrame) TurnPage(-1);
            else if (Mouse.current != null)
            {
                // A trackpad can send a new delta every frame, including after release.
                // Stop at the ends instead of cycling through the same list repeatedly.
                float scroll = Mouse.current.scroll.ReadValue().y;
                double now = Time.realtimeSinceStartupAsDouble;
                if (scroll == 0f || now < scrollReady) return;
                scrollReady = now + .18;
                if (scroll < 0 && pageIndex < PageCount - 1) TurnPage(1);
                else if (scroll > 0 && pageIndex > 0) TurnPage(-1);
            }
        }
    }
}
