#region Usings
using System.Reflection;
#endregion

namespace ZhEaIsNsAaBn.Serilog.BasicLog.Internal;

/// <summary>One property of a <see cref="LogIgnorePlan"/>: how to read it, its serialized name, and its ignore mode.</summary>
internal sealed record LogIgnoreProperty( PropertyInfo Property, string SerializedName, LogIgnoreMode? Mode );
