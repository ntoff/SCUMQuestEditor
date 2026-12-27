using System.Globalization;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;

namespace SCUMQuestEditor
{
    /// <summary>
    /// Sizes the columns of a ListView's GridView so that each column fits its
    /// header and cell content. WPF's built-in column auto-sizing is unreliable
    /// (it depends on which cells happen to be realized) and fixed widths do not
    /// adapt to the data, so column widths are measured with FormattedText and
    /// applied explicitly.
    /// </summary>
    internal static class GridViewColumnAutoFit
    {
        /// <summary>Horizontal breathing room added around the widest text of a column.</summary>
        private const double HorizontalPadding = 28;

        /// <summary>Lower bound so a column never becomes unusably narrow.</summary>
        private const double MinColumnWidth = 40;

        /// <summary>
        /// Sets the Width of every column that is bound to a simple property
        /// (DisplayMemberBinding="{Binding SomeProperty}") so that it fits its
        /// header and the current cell values. Columns with templates or complex
        /// bindings are left untouched. Safe to call repeatedly; call it after
        /// the ListView's items change.
        /// </summary>
        public static void AutoFit(ListView? listView)
        {
            if (listView?.View is not GridView gridView) return;

            Typeface cellTypeface = new(listView.FontFamily, listView.FontStyle, listView.FontWeight, listView.FontStretch);
            // Column headers are rendered semi-bold (see the CompactColumnHeader style).
            Typeface headerTypeface = new(listView.FontFamily, listView.FontStyle, FontWeights.SemiBold, listView.FontStretch);
            double pixelsPerDip = VisualTreeHelper.GetDpi(listView).PixelsPerDip;

            foreach (GridViewColumn column in gridView.Columns)
            {
                string? propertyName = GetSimpleBindingPath(column.DisplayMemberBinding);
                if (propertyName is null) continue;

                double widest = MeasureText(column.Header?.ToString() ?? string.Empty, headerTypeface, listView.FontSize, pixelsPerDip);

                foreach (var item in listView.Items)
                {
                    PropertyInfo? property = item.GetType().GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance);
                    if (property is null) continue;

                    string text = property.GetValue(item)?.ToString() ?? string.Empty;
                    widest = System.Math.Max(widest, MeasureText(text, cellTypeface, listView.FontSize, pixelsPerDip));
                }

                column.Width = System.Math.Max(MinColumnWidth, widest + HorizontalPadding);
            }
        }

        /// <summary>
        /// Returns the property path of a simple {Binding SomeProperty}, or null for
        /// anything that cannot be resolved without a data context (complex paths,
        /// indexers, non-Binding bases).
        /// </summary>
        private static string? GetSimpleBindingPath(BindingBase? binding)
        {
            if (binding is Binding { Path: { } path })
            {
                string pathText = path.Path;
                if (pathText.Length > 0 && !pathText.Contains('.') && !pathText.Contains('['))
                {
                    return pathText;
                }
            }
            return null;
        }

        private static double MeasureText(string text, Typeface typeface, double fontSize, double pixelsPerDip)
        {
            if (string.IsNullOrEmpty(text)) return 0;

            FormattedText formatted = new(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
                typeface, fontSize, Brushes.Black, pixelsPerDip);
            return formatted.WidthIncludingTrailingWhitespace;
        }
    }
}
