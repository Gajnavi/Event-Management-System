using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EventManagementSystem
{
    //HASH ENTRY CLASS, represents key-value pairs for the hash table
    public class HashEntry<TKey, TValue>
    {
        private TKey key;
        private TValue value;

        //Constructor
        public HashEntry(TKey key, TValue value)
        {
            this.key = key;
            this.value = value;
        }

        //Getters and Setters
        public TKey GetKey()
        {
            return key;
        }

        public TValue GetValue()
        {
            return value;
        }

        public void SetValue(TValue value)
        {
            this.value = value;
        }
    }
}
