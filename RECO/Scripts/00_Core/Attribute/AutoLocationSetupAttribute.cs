using System;
using UnityEngine;

namespace RECO.Core
{
    /// <summary>
    /// エディタ拡張ツールから、親の LocationIdentifier を自動設定するための属性
    /// </summary>
    [AttributeUsage(AttributeTargets.Field, Inherited = true, AllowMultiple = false)]
    public class AutoLocationSetupAttribute : PropertyAttribute { }
}