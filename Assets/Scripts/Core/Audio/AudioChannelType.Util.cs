using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Reflection;
using System.Runtime.CompilerServices;
using Core;
namespace Audio
{
    public static partial class AudioChannelType
    {
        public static IReadOnlyDictionary<string, int> Channels => Catalog.Channels;

        private static class Catalog
        {
            internal static readonly IReadOnlyDictionary<string, int> Channels = DiscoverChannels();

            private static IReadOnlyDictionary<string, int> DiscoverChannels()
            {
                var channels = new SortedDictionary<string, int>(StringComparer.Ordinal);
                foreach (var group in typeof(AudioChannelType).GetNestedTypes(BindingFlags.Public))
                {
                    foreach (var field in group.GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
                    {
                        if (field.FieldType == typeof(int) && (field.IsInitOnly || field.IsLiteral))
                            channels.Add($"{group.Name}.{field.Name}", (int)field.GetValue(null));
                    }
                }

                return new ReadOnlyDictionary<string, int>(channels);
            }
        }

        /// <summary>为AudioChannel生成唯一标识ID </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static int GenerateChannelName<T>(string name)
        {
            var fullname=$"{typeof(AudioChannelType).FullName}.{typeof(T).FullName}.{name}";
            return RuntimeID.ToRuntimeID(fullname);
        }
    }

}
