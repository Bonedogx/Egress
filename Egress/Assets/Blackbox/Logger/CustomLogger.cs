using System;
using System.IO;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace Blackbox.Logger {
    public static class CustomLogger {
        #region Private API
        private static string GetColor(string name) {
            var hue = (uint)name.GetHashCode() / (float)uint.MaxValue;
            var color = Color.HSVToRGB(hue, 0.5f, 1f);
            return ColorUtility.ToHtmlStringRGBA(color);
        }
        #endregion
        
        #region Public API
        /// <summary>
        /// Logs into console with a Color
        /// </summary>
        /// <param name="showInConsole">Do you want to show this log in the console?</param>
        /// <param name="message">What is the message you want to log</param>
        /// <param name="file"> can be empty, will find the file path of the script you are using to log</param>
        [HideInCallstack]
        public static void Log(bool showInConsole, object message, [CallerFilePath] string file = " ") {
            if (!showInConsole) {
                return; 
            }
            var className = Path.GetFileNameWithoutExtension(file);
            var color = GetColor(className);
            Debug.Log($"<color=#{color}><b>[{className}]</color> {message}");
        }
        
        /// <summary>
        /// Logs an Error in Console with Red Color
        /// </summary>
        /// <param name="showInConsole">Do you want to show this log in the console?</param>
        /// <param name="message">What is the message you want to log</param>
        /// <param name="file"> can be empty, will find the file path of the script you are using to log</param>
        [HideInCallstack]
        public static void LogError(bool showInConsole, object message, [CallerFilePath] string file = " ") {
            if (!showInConsole) {
                return; 
            }
            var className = Path.GetFileNameWithoutExtension(file);
            var fileColor = GetColor(className);
            string redHex = ColorUtility.ToHtmlStringRGBA(Color.red);
            Debug.LogError($"<color=#{fileColor}><b>[{className}]</b></color> <color=#{redHex}>{message}</color>");
        }
        
        /// <summary>
        /// Logs a Warning in console with Yellow Color
        /// </summary>
        /// <param name="showInConsole">Do you want to show this log in the console?</param>
        /// <param name="message">What is the message you want to log</param>
        /// <param name="file"> can be empty, will find the file path of the script you are using to log</param>
        [HideInCallstack]
        public static void LogWarning(bool showInConsole, object message, [CallerFilePath] string file = " ") {
            if (!showInConsole) {
                return; 
            }
            var className = Path.GetFileNameWithoutExtension(file);
            var fileColor = GetColor(className);
            string yellowHex = ColorUtility.ToHtmlStringRGBA(Color.yellow);
            Debug.LogWarning($"<color=#{fileColor}><b>[{className}]</b></color> <color=#{yellowHex}>{message}</color>");
        }

        [HideInCallstack]
        public static void Assert(bool condition, bool showInConsole, object message, [CallerFilePath] string file = " ") {
            if (!showInConsole) {
                return;
            }
            
            var className = Path.GetFileNameWithoutExtension(file);
            var fileColor = GetColor(className);
            string formattedMessage = $"<color=#{fileColor}><b>[{className}]</b></color> <b>Assertion Failed:</b> {message}";
            Debug.Assert(condition, formattedMessage);
        }
        
        /// <summary>
        /// Pauses the Editor or logs a break message
        /// </summary>
        /// <param name="showInConsole"></param>
        /// <param name="message"></param>
        /// <param name="file"></param>
        [HideInCallstack]
        public static void Break(bool showInConsole, object message, [CallerFilePath] string file = " ") {
            if (!showInConsole) {
                return;
            }

            var className = Path.GetFileNameWithoutExtension(file);
            var fileColor = GetColor(className);
            Debug.LogWarning($"<color=#{fileColor}><b>[{className}]</b></color> <b>BREAK TRIGGERED:</b> {message}");
            Debug.Break();
        }
        #endregion
    }
}