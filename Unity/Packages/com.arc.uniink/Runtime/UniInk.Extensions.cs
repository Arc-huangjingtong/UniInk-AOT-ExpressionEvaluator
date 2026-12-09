namespace Arc.UniInk
{

    /*==================================================  SUMMARY  ===================================================*/
    /* Title    :  UniInk_Extensions (https://github.com/Arc-huangjingtong/UniInk-AOT-ExpressionEvaluator)            */
    /* Author   :  Arc (https://github.com/Arc-huangjingtong)                                                         */
    /* Version  :  3.0.0                                                                                              */
    /* Licence  :  MIT (https://github.com/Arc-huangjingtong/UniInk-AOT-ExpressionEvaluator/blob/main/LICENSE)        */
    /* Desc     :  The tools a project does not always need : strip the comments of a source , read a typed result    */
    /* ============================================================================================================== */

    /*===================================================  GUIDE  ====================================================*/
    /* This file is optional . UniInk.cs evaluates an expression and a script on its own ; everything below is the    */
    /* convenience layer beside it , kept separate so a project that only evaluates does not have to carry it .       */
    /*                                                                                                                */
    /*    // 1.1 read a typed result , null when the type does not match                                              */
    /*    var age  = ink.EvaluateInt("25 + 5");        // int?     -> 30                                              */
    /*    var open = ink.EvaluateBool("hp > 0");       // bool?    -> true                                            */
    /*                                                                                                                */
    /*    // 1.2 strip the comments of a script before it is stored or logged                                         */
    /*    var clean = UniInkExtensions.RemoveComments(script);                                                        */
    /*                                                                                                                */
    /* The evaluator itself skips comments while it lexes , so RemoveComments is only for a caller that wants the      */
    /* text , not for the engine .                                                                                    */
    /*================================================================================================================*/


    using System;


    /// <summary> The tools that live beside the evaluator : they need nothing the engine does not already provide </summary>
    /// <remarks> [⚠] not guaranteed zero GC : RemoveComments builds a new string , the two helpers allocate nothing </remarks>
    public static class UniInkExtensions
    {
        /***************************************************  APIs  ***************************************************/

        /// <summary> Evaluate an expression that must answer an int </summary>
        /// <param name="ink"> the evaluator </param>
        /// <param name="expression"> the expression or script to evaluate </param>
        /// <returns> the value , or null when the result is not an int </returns>
        public static int? EvaluateInt(this UniInk ink, string expression)
        {
            var value = ink.Evaluate(expression);

            return value.ValueType is TypeCode.Int32 ? value.ValueInt : null;
        }

        /// <summary> Evaluate an expression that must answer a bool </summary>
        /// <param name="ink"> the evaluator </param>
        /// <param name="expression"> the expression or script to evaluate </param>
        /// <returns> the value , or null when the result is not a bool </returns>
        public static bool? EvaluateBool(this UniInk ink, string expression)
        {
            var value = ink.Evaluate(expression);

            return value.ValueType is TypeCode.Boolean ? value.ValueBool : null;
        }

        /**************************************************  Helper  **************************************************/

        /// <summary> Strip the line and block comments , keeping string literals untouched </summary>
        /// <param name="script"> the source to clean </param>
        /// <returns> the source without its comments </returns>
        /// <remarks> The engine does not need this : the lexer steps over a comment while it reads . </remarks>
        public static string RemoveComments(this string script)
        {
            var builder  = new System.Text.StringBuilder(script.Length);
            var inString = false;
            var inChar   = false;

            for (var i = 0 ; i < script.Length ; i++)
            {
                var c = script[i];

                if (inString || inChar)
                {
                    builder.Append(c);

                    if (c == '\\' && i + 1 < script.Length)
                    {
                        builder.Append(script[++i]);

                        continue;
                    }

                    if (c == '"'  && inString) inString = false;
                    if (c == '\'' && inChar) inChar     = false;

                    continue;
                }

                if (c == '"')
                {
                    inString = true;
                    builder.Append(c);
                    continue;
                }

                if (c == '\'')
                {
                    inChar = true;
                    builder.Append(c);
                    continue;
                }

                if (c == '/' && i + 1 < script.Length)
                {
                    if (script[i + 1] == '/')
                    {
                        while (i < script.Length && script[i] != '\n') i++;

                        if (i < script.Length) builder.Append('\n');

                        continue;
                    }

                    if (script[i + 1] == '*')
                    {
                        i += 2;

                        while (i + 1 < script.Length && !(script[i] == '*' && script[i + 1] == '/')) i++;

                        i++;

                        continue;
                    }
                }

                builder.Append(c);
            }

            return builder.ToString();
        }
    }

}
