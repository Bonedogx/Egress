using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Blackbox.Editor.Attributes {
    public class InterfaceReference<TInterface, TObject> where TObject : Object where TInterface : class {
        [SerializeField, HideInInspector] private TObject underlyingValue;

        public TInterface value {
            get => underlyingValue switch {
                null => null,
                TInterface @interface => @interface,
                _ => throw new InvalidOperationException(
                    $"{underlyingValue} is not a valid interface {nameof(TInterface)}")
            };
            set => underlyingValue = value switch {
                null => null,
                TObject newValue => newValue,
                _ => throw new ArgumentException($"{value} needs to be of type {typeof(TObject)}", string.Empty)
            };
        }

        public TObject UnderlayingValue {
            get => underlyingValue;
            set => underlyingValue = value;
        }

        public InterfaceReference() {
            
        }

        public InterfaceReference(TObject target) => underlyingValue = target;
        
        public InterfaceReference(TInterface @interface) => UnderlayingValue = @interface as TObject;
    }
}