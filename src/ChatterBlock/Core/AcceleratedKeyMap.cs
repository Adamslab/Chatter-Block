using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace KeyboardChatterBlocker
{
    public class AcceleratedKeyMap<T>
    {
        public void Remove(Keys key)
        {
            if ((int)key >= 0 && (int)key < 1024) AccelerationArray[(int)key] = default;
            MainDictionary.Remove(key);
        }

        public void Clear()
        {
            Array.Clear(AccelerationArray, 0, AccelerationArray.Length);
            MainDictionary.Clear();
        }

        public readonly T[] AccelerationArray = new T[1024];
        public readonly Dictionary<Keys, T> MainDictionary = new Dictionary<Keys, T>(1024);
        public T this[Keys key]
        {
            get
            {
                if ((int)key >= 0 && (int)key < 1024)
                {
                    return AccelerationArray[(int)key];
                }
                return MainDictionary.TryGetValue(key, out T result) ? result : default;
            }
            set
            {
                if ((int)key >= 0 && (int)key < 1024)
                {
                    AccelerationArray[(int)key] = value;
                }
                MainDictionary[key] = value;
            }
        }
    }
}
