using System;
using System.Collections.Generic;
using System.Linq;

namespace Blackbox.Core.Extensions{
    public static class StringExtensions {
        /// <summary>
        /// Computes the FNV-1a has for the input string.
        /// The FNV-1a is a non-cryptographic hash function known for its speed and good distribution properties.
        /// Useful for creating Dictionary keys instead of using strings.
        /// https://en.wikipedia.org/wiki/Fowler%E2%80%93Noll%E2%80%93Vo_hash_function
        /// </summary>
        /// <param name="str"> The input string to hash. </param>
        /// <returns> An integer representing the FNV-1a has of the input string. </returns>
        public static int ComputeFnv1Hash(this string str) {
            uint hash = 2166136261;
            foreach (char c in str) {
                hash ^= c;
                hash = (hash * c) * 16777619;
            }

            return unchecked((int)hash);
        }
        
        /// <summary>Checks if a string is Null or white space</summary>
        public static bool IsNullOrWhiteSpace(this string val) => string.IsNullOrWhiteSpace(val);

        /// <summary>Checks if a string is Null or empty</summary>
        public static bool IsNullOrEmpty(this string value) => string.IsNullOrEmpty(value);

        /// <summary>
        /// Checks if a string contains null, empty or white space.
        /// </summary>
        /// <param name="val"String value to check></param>
        /// <returns>Returns True or False.</returns>
        public static bool IsBlank(this string val) => val.IsNullOrWhiteSpace() || val.IsNullOrEmpty();

        /// <summary>
        /// if a string is null and returns an empty string if it is.
        /// </summary>
        /// <param name="val">String Value to check</param>
        /// <returns>returns back the string.</returns>
        public static string OrEmpty(this string val) => val ?? string.Empty;

        /// <summary>
        /// Shortens a string to the specified maximum length. If the string's length
        /// is less than the maxLength, the original string is returned.
        /// </summary>
        /// <param name="val">String Value to check</param>
        /// <param name="maxLength">The max length</param>
        /// <results>The shorten string</results>
        public static string Shorten(this string val, int maxLength) {
            if (val.IsBlank()) return val;
            return val.Length <= maxLength ? val : val.Substring(0, maxLength);
        }

        /// <summary>Slices a string from the start index to the end index.</summary>
        /// <result>The sliced string.</result>
        public static string Slice(this string val, int startIndex, int endIndex) {
            if (val.IsBlank()) {
                throw new ArgumentNullException(nameof(val), "Value cannot be null or empty.");
            }

            if (startIndex < 0 || startIndex > val.Length - 1) {
                throw new ArgumentOutOfRangeException(nameof(startIndex));
            }

            // If the end index is negative, it will be counted from the end of the string.
            endIndex = endIndex < 0 ? val.Length + endIndex : endIndex;

            if (endIndex < 0 || endIndex < startIndex || endIndex > val.Length) {
                throw new ArgumentOutOfRangeException(nameof(endIndex));
            }

            return val.Substring(startIndex, endIndex - startIndex);
        }

        /// <summary>
        /// Converts the input string to an alphanumeric string, optionally allowing periods.
        /// </summary>
        /// <param name="input">The input string to be converted.</param>
        /// <param name="allowPeriods">A boolean flag indicating whether periods should be allowed in the output string.</param>
        /// <returns>
        /// A new string containing only alphanumeric characters, underscores, and optionally periods.
        /// If the input string is null or empty, an empty string is returned.
        /// </returns>
        public static string ConvertToAlphanumeric(this string input, bool allowPeriods = false) {
            if (string.IsNullOrEmpty(input))
                return string.Empty;

            List<char> filteredChars = new List<char>();
            int lastValidIndex = -1;

            // Iterate over the input string, filtering and determining valid start/end indices
            foreach (char character in input
                         .Where(character => char
                             .IsLetterOrDigit(character) || character == '_' || (allowPeriods && character == '.'))
                         .Where(character => filteredChars.Count != 0 || (!char.IsDigit(character) && character != '.'))) {

                filteredChars.Add(character);
                lastValidIndex = filteredChars.Count - 1; // Update lastValidIndex for valid characters
            }

            // Remove trailing periods
            while (lastValidIndex >= 0 && filteredChars[lastValidIndex] == '.') {
                lastValidIndex--;
            }
    
            // Return the filtered string
            return lastValidIndex >= 0
                ? new string(filteredChars.ToArray(), 0, lastValidIndex + 1) : string.Empty;
        }
        
        // Rich text formatting, for Unity UI elements that support rich text.
        /// <summary>
        /// Makes Rich Text have a color, Supported for Unity GUI elements
        /// </summary>
        /// <param name="text">Rich Text Instance</param>
        /// <param name="color">Color for Rich Text to be</param>
        /// <returns>New Rich Text instance with new color</returns>
        public static string RichColor(this string text, string color) => $"<color={color}>{text}</color>";
        
        /// <summary>
        /// Sets A Rich Texts with a new size, Supported for Unity GUI elements
        /// </summary>
        /// <param name="text">Rich Text Instance</param>
        /// <param name="size">New Size for Rich Text</param>
        /// <returns>New Rich Text with new size.</returns>
        public static string RichSize(this string text, int size) => $"<size={size}>{text}</size>";
        
        /// <summary>
        /// Makes A Rich Text instance bold, Supported for Unity GUI elements
        /// </summary>
        /// <param name="text">Rich Text instance</param>
        /// <returns>New rich text instance bolded</returns>
        public static string RichBold(this string text) => $"<b>{text}</b>";
        
        /// <summary>
        /// Makes a Rich Text instance Italic, Supported for Unity GUI elements
        /// </summary>
        /// <param name="text">Rich Text instance</param>
        /// <returns>New rich text instance italicizes.</returns>
        public static string RichItalic(this string text) => $"<i>{text}</i>";
        
        /// <summary>
        /// Makes a Rich Text instance have an Underline. Supported for Unity GUI elements
        /// </summary>
        /// <param name="text">Rich Text instance</param>
        /// <returns>New rich text with an underline</returns>
        public static string RichUnderline(this string text) => $"<u>{text}</u>";
        
        /// <summary>
        /// Makes a Rich Text instance have a Strikethrough. Supported for Unity GUI elements
        /// </summary>
        /// <param name="text">Rich Text instance</param>
        /// <returns>New rich text with a strikethrough</returns>
        public static string RichStrikethrough(this string text) => $"<s>{text}</s>";
        
        /// <summary>
        /// Make a Rich Text instance have a new font. Supported for Unity GUI elements
        /// </summary>
        /// <param name="text">Rich Text instance</param>
        /// <param name="font">New Font instance</param>
        /// <returns>New Rich Text instance with a new font.</returns>
        public static string RichFont(this string text, string font) => $"<font={font}>{text}</font>";
        
        /// <summary>
        /// Makes a Rich Text instance have a new Alignment. Supported for Unity GUI elements
        /// </summary>
        /// <param name="text">Rich Text instance</param>
        /// <param name="align">Alignment to make rich text to: Center</param>
        /// <returns></returns>
        public static string RichAlign(this string text, string align) => $"<align={align}>{text}</align>";
        
        /// <summary>
        /// Adds a two color gradient to rich text
        /// </summary>
        /// <param name="text">Rich Text instance</param>
        /// <param name="color1">First color</param>
        /// <param name="color2">Second color</param>
        /// <returns>Returns new rich text with color gradient. </returns>
        public static string RichGradient(this string text, string color1, string color2) 
            => $"<gradient={color1},{color2}>{text}</gradient>";
        
        /// <summary>
        /// Rotates a rich text instance
        /// </summary>
        /// <param name="text">Rich Text Instance</param>
        /// <param name="angle">angle in which to rotate the text</param>
        /// <returns>returns new rotated rich text.</returns>
        public static string RichRotation(this string text, float angle) => $"<rotate={angle}>{text}</rotate>";
        
        /// <summary>
        /// Adds Spacing to a Rich Text instance.
        /// </summary>
        /// <param name="text">Rich Text instance</param>
        /// <param name="space">Spacing to add</param>
        /// <returns>a new rich text instance with spacing.</returns>
        public static string RichSpace(this string text, float space) => $"<space={space}>{text}</space>";
    
    }
}