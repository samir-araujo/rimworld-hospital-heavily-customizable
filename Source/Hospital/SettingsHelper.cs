using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using Verse;

namespace Hospital;

    //thanks to AlexTD for the below code!
internal static class SettingsHelper
{
    private static readonly Dictionary<string, string> TextBuffers = new Dictionary<string, string>();
    private static readonly Dictionary<string, float> LastSyncedValues = new Dictionary<string, float>();

    public static void SliderLabeled(
        this Listing_Standard ls,
        string label,
        ref int val,
        string format,
        float min = 0f,
        float max = 100f,
        string tooltip = null,
        float step = 1f,
        string unit = null)
    {
        float fVal = val;
        SliderLabeledCore(ls, label, ref fVal, min, max, tooltip, step, isPercent: false, isInt: true, unit: unit);
        val = Mathf.Clamp(Mathf.RoundToInt(fVal), Mathf.RoundToInt(min), Mathf.RoundToInt(max));
    }

    public static void SliderLabeled(
        this Listing_Standard ls,
        string label,
        ref float val,
        string format,
        float min = 0f,
        float max = 1f,
        string tooltip = null,
        float step = 0f,
        bool isPercent = false,
        string unit = null)
    {
        if (!isPercent && format != null && format.EndsWith("%", StringComparison.Ordinal))
        {
            isPercent = true;
        }
        SliderLabeledCore(ls, label, ref val, min, max, tooltip, step, isPercent: isPercent, isInt: false, unit: unit);
    }

    private static void SliderLabeledCore(
        Listing_Standard ls,
        string label,
        ref float val,
        float min,
        float max,
        string tooltip,
        float step,
        bool isPercent,
        bool isInt,
        string unit)
    {
        if (step <= 0f)
        {
            if (isPercent) step = 0.05f;
            else if (max - min >= 500f) step = 10f;
            else if (max - min >= 10f) step = 1f;
            else step = 0.1f;
        }

        float fineStep = isPercent
            ? 0.01f
            : (isInt || step >= 1f ? 1f : Mathf.Max(0.01f, step * 0.1f));
        float coarseStep = step * 10f;

        string suffix = isPercent ? "%" : (unit ?? string.Empty);
        bool hasSuffix = !string.IsNullOrEmpty(suffix);

        const float btnSize = 22f;
        const float gap = 4f;
        const float inputWidth = 64f;
        float suffixWidth = hasSuffix ? 16f : 0f;

        float descWidth = Mathf.Floor(ls.ColumnWidth * 0.50f);
        float labelHeight = Text.CalcHeight(label, descWidth);
        float rowHeight = Mathf.Max(Text.LineHeight, 26f, labelHeight + 4f);
        Rect fullRect = ls.GetRect(height: rowHeight);

        float rightX = fullRect.x + descWidth + gap;
        float rightWidth = fullRect.width - descWidth - gap;
        float fixedControlsWidth = btnSize + gap + gap + btnSize + gap + inputWidth + (hasSuffix ? suffixWidth : 0f);
        float sliderWidth = Mathf.Max(60f, rightWidth - fixedControlsWidth);

        float ctrlH = 24f;
        float ctrlY = fullRect.y + (rowHeight - ctrlH) * 0.5f;

        Rect descLabelRect = new Rect(fullRect.x, fullRect.y, descWidth, rowHeight);
        Rect minusBtnRect = new Rect(rightX, fullRect.y + (rowHeight - btnSize) * 0.5f, btnSize, btnSize);
        Rect sliderRect = new Rect(minusBtnRect.xMax + gap, ctrlY, sliderWidth, ctrlH);
        Rect plusBtnRect = new Rect(sliderRect.xMax + gap, fullRect.y + (rowHeight - btnSize) * 0.5f, btnSize, btnSize);
        Rect inputRect = new Rect(plusBtnRect.xMax + gap, ctrlY + 1f, inputWidth, ctrlH - 2f);
        Rect suffixRect = new Rect(inputRect.xMax + 2f, ctrlY, suffixWidth, ctrlH);

        TextAnchor anchor = Text.Anchor;
        Text.Anchor = TextAnchor.MiddleLeft;
        Widgets.Label(rect: descLabelRect, label: label);

        bool valueChangedExternally = false;
        float activeDelta = Event.current.control ? fineStep : (Event.current.shift ? coarseStep : step);

        if (Widgets.ButtonText(minusBtnRect, "-"))
        {
            val = ClampAndClean(val - activeDelta, min, max, isInt);
            valueChangedExternally = true;
            GUI.FocusControl(null);
        }

        float sliderResult = Widgets.HorizontalSlider(rect: sliderRect, value: val, min: min, max: max, middleAlignment: true);
        if (Mathf.Abs(sliderResult - val) > 0.0001f)
        {
            float snapped = Mathf.Round(sliderResult / step) * step;
            val = ClampAndClean(snapped, min, max, isInt);
            valueChangedExternally = true;
            GUI.FocusControl(null);
        }

        if (Widgets.ButtonText(plusBtnRect, "+"))
        {
            val = ClampAndClean(val + activeDelta, min, max, isInt);
            valueChangedExternally = true;
            GUI.FocusControl(null);
        }

        string controlName = "HospitalSlider_" + label;
        bool isFocused = GUI.GetNameOfFocusedControl() == controlName;

        if (!TextBuffers.TryGetValue(controlName, out string buffer)
            || valueChangedExternally
            || !LastSyncedValues.TryGetValue(controlName, out float lastSynced)
            || Mathf.Abs(lastSynced - val) > 0.0001f
            || !isFocused)
        {
            buffer = FormatEditableValue(val, isPercent, isInt);
            TextBuffers[controlName] = buffer;
            LastSyncedValues[controlName] = val;
        }

        GUI.SetNextControlName(controlName);
        string edited = Widgets.TextField(inputRect, buffer);
        if (edited != buffer)
        {
            TextBuffers[controlName] = edited;
            string normalized = edited.Trim().Replace("%", string.Empty).Replace(',', '.');
            if (float.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed))
            {
                float converted = isPercent ? parsed / 100f : parsed;
                val = ClampAndClean(converted, min, max, isInt);
                LastSyncedValues[controlName] = val;
            }
        }

        if (hasSuffix)
        {
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(suffixRect, suffix);
        }

        string stepDisplay = FormatStep(step, isPercent, suffix);
        string coarseDisplay = FormatStep(coarseStep, isPercent, suffix);
        string fineDisplay = FormatStep(fineStep, isPercent, suffix);
        string btnTip = "HospitalSliderFineControlTooltip".Translate(stepDisplay, coarseDisplay, fineDisplay);
        TooltipHandler.TipRegion(minusBtnRect, btnTip);
        TooltipHandler.TipRegion(plusBtnRect, btnTip);

        if (!tooltip.NullOrEmpty())
        {
            TooltipHandler.TipRegion(rect: descLabelRect, tip: tooltip);
            TooltipHandler.TipRegion(rect: sliderRect, tip: tooltip);
            TooltipHandler.TipRegion(rect: inputRect, tip: tooltip);
        }

        Text.Anchor = anchor;
        ls.Gap(gapHeight: ls.verticalSpacing);
    }

    private static float ClampAndClean(float value, float min, float max, bool isInt)
    {
        float clamped = Mathf.Clamp(value, min, max);
        if (isInt)
        {
            return Mathf.Round(clamped);
        }
        return Mathf.Round(clamped * 1000f) / 1000f;
    }

    private static string FormatEditableValue(float val, bool isPercent, bool isInt)
    {
        if (isInt)
        {
            return Mathf.RoundToInt(val).ToString(CultureInfo.InvariantCulture);
        }
        float display = isPercent ? val * 100f : val;
        if (Mathf.Abs(display - Mathf.Round(display)) < 0.005f)
        {
            return Mathf.RoundToInt(display).ToString(CultureInfo.InvariantCulture);
        }
        return (Mathf.Round(display * 100f) / 100f).ToString("0.##", CultureInfo.InvariantCulture);
    }

    private static string FormatStep(float step, bool isPercent, string suffix)
    {
        float display = isPercent ? step * 100f : step;
        string num = Mathf.Abs(display - Mathf.Round(display)) < 0.005f
            ? Mathf.RoundToInt(display).ToString(CultureInfo.InvariantCulture)
            : (Mathf.Round(display * 100f) / 100f).ToString("0.##", CultureInfo.InvariantCulture);
        return string.IsNullOrEmpty(suffix) ? num : num + suffix;
    }

    public static void FloatRange(this Listing_Standard ls, string label, ref FloatRange range, float min = 0f, float max = 1f, string tooltip = null, ToStringStyle valueStyle = ToStringStyle.FloatTwo)
    {
        Rect rect = ls.GetRect(height: Text.LineHeight);
        Rect rect2 = rect.LeftPart(pct: .70f).Rounded();
        Rect rect3 = rect.RightPart(pct: .30f).Rounded().LeftPart(pct: .9f).Rounded();
        rect3.yMin -= 5f;
        //Rect rect4 = rect.RightPart(.10f).Rounded();

        TextAnchor anchor = Text.Anchor;
        Text.Anchor = TextAnchor.MiddleLeft;
        Widgets.Label(rect: rect2, label: label);

        Text.Anchor = TextAnchor.MiddleRight;
        int id = ls.CurHeight.GetHashCode();
        Widgets.FloatRange(rect: rect3, id: id, range: ref range, min: min, max: max, labelKey: null, valueStyle: valueStyle);
        if (!tooltip.NullOrEmpty())
        {
            TooltipHandler.TipRegion(rect: rect, tip: tooltip);
        }
        Text.Anchor = anchor;
        ls.Gap(gapHeight: ls.verticalSpacing);
    }


    public static Rect GetRect(this Listing_Standard listing_Standard, float? height = null)
    {
        return listing_Standard.GetRect(height: height ?? Text.LineHeight);
    }

    //thanks to Why_is_that for the below
    public static void AddLabeledRadioList(this Listing_Standard listing_Standard, string header, string[] labels, ref string val, float? headerHeight = null)
    {
        //listing_Standard.Gap();
        if (header != string.Empty) { Widgets.Label(rect: listing_Standard.GetRect(height: headerHeight), label: header); }
        listing_Standard.AddRadioList<string>(GenerateLabeledRadioValues(labels: labels), ref val);
    }

    //public static void AddLabeledRadioList<T>(this Listing_Standard listing_Standard, string header, Dictionary<string, T> dict, ref T val, float? headerHeight = null)
    //{
    //    listing_Standard.Gap();
    //    if (header != string.Empty) { Widgets.Label(listing_Standard.GetRect(headerHeight), header); }
    //    listing_Standard.AddRadioList<T>(GenerateLabeledRadioValues<T>(dict), ref val);
    //}

    private static void AddRadioList<T>(this Listing_Standard listing_Standard, List<LabeledRadioValue<T>> items, ref T val, float? height = null)
    {
        foreach (LabeledRadioValue<T> item in items)
        {
            //listing_Standard.Gap();
            Rect lineRect = listing_Standard.GetRect(height: height);
            if (Widgets.RadioButtonLabeled(rect: lineRect, labelText: item.Label, chosen: EqualityComparer<T>.Default.Equals(x: item.Value, y: val)))
                val = item.Value;
        }
    }

    private static List<LabeledRadioValue<string>> GenerateLabeledRadioValues(string[] labels)
    {
        List<LabeledRadioValue<string>> list = new List<LabeledRadioValue<string>>();
        foreach (string label in labels)
        {
            list.Add(item: new LabeledRadioValue<string>(label: label, val: label));
        }
        return list;
    }

    //// (label, value) => (key, value)
    //private static List<LabeledRadioValue<T>> GenerateLabeledRadioValues<T>(Dictionary<string, T> dict)
    //{
    //    List<LabeledRadioValue<T>> list = new List<LabeledRadioValue<T>>();
    //    foreach (KeyValuePair<string, T> entry in dict)
    //    {
    //        list.Add(new LabeledRadioValue<T>(entry.Key, entry.Value));
    //    }
    //    return list;
    //}

    public class LabeledRadioValue<T>
    {
        private string label;
        private T val;

        public LabeledRadioValue(string label, T val)
        {
            this.Label = label;
            this.Value = val;
        }

        public string Label
        {
            get => this.label;
            set => this.label = value;
        }

        public T Value
        {
            get => this.val;
            set => this.val = value;
        }

    }
}