using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EventManagementSystem
{
    //ACTUAL HASH TABLE CLASS, can now handle key-value pairs
    // Keys must maintain consistent hash codes and equality behaviour while stored in the hash table
    public class HashTable<TKey, TValue>
    {
        private LinkedList<HashEntry<TKey, TValue>>[] buckets;
        private int capacity;
        private int count;  //count represents the number of entries in the table
        private const double LoadFactorThreshold = 0.75; //Load factor threshold for the hash table

        //Constructor
        public HashTable(int capacity)
        {
            //Making sure that capacity is greater than zero to avoid errors
            if (capacity <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(capacity),
                    "Capacity must be greater than zero."
                );
            }

            //Initialise count to 0
            count = 0;

            this.capacity = capacity;
            //Creating an array of linked lists based on the capacity
            buckets = new LinkedList<HashEntry<TKey, TValue>>[capacity];

            //Filling each bucket with a LinkedList object
            for (int i = 0; i < capacity; i++)
            {
                buckets[i] = new LinkedList<HashEntry<TKey, TValue>>();
            }
        }

        //Function to obtain the number of entries
        public int GetCount()
        {
            return count;
        }

        //Hashing algorithm functions
        //Using method overloads (methods having the same name but a different parameters
        //One hash method is for calculating an index using the current capacity of the table
        //The other hash method calculates an index based on a new capacity during the resizing process
        private int Hash(TKey key, int targetCapacity)  //Calculates index based on new capacity during resizing
        {
            //Make sure the key is not null
            if (object.ReferenceEquals(key, null))
            {
                throw new ArgumentNullException(nameof(key));
            }

            //Generate hash code, uint make sure no negative ints
            uint hashCode = unchecked((uint)key.GetHashCode());
            //Generate an index
            int index = (int)(hashCode % (uint)targetCapacity);

            return index;
        }

        private int Hash(TKey key)  //Calcuates an index using current table capacity
        {
            return Hash(key, capacity);
        }


        //Function to compare keys, private since it is only a helper function
        //Called in LinkedList class by reference through a delegate, no need to be public for that to work
        private bool CompareKeys(HashEntry<TKey, TValue> entry, TKey key)
        {
            if (EqualityComparer<TKey>.Default.Equals(entry.GetKey(), key))
            {
                return true;
            }

            return false;
        }


        //Function to insert key-value pair in the hash table
        //Uses helper functions like Hash to calculate bucket indexes
        //Also uses TryFind from LinkedList to handle duplicate keys
        public bool Insert(TKey key, TValue value)
        {

            HashEntry<TKey, TValue> existingEntry;
            //Generated bucket index
            int index = Hash(key);
            //Exists is used to check whether key already exists
            bool exists;

            //Check if key already exists
            exists = buckets[index].TryFind(key, CompareKeys, out existingEntry);

            //Key already exists
            if (exists)
            {
                return false; //No insertion
            }
            //Key doesn't exist
            else
            {
                //Calculating the predicted load factor with the new entry
                //If it's exceeded, we aresize the table before adding the new entry
                //Else we simply add the entry as usual
                double predictedLoadFactor;

                predictedLoadFactor = (count + 1.0) / capacity;

                if (predictedLoadFactor > LoadFactorThreshold)
                {
                    //Resizing necessary
                    Resize();
                    //Recalculate the index after resizing
                    index = Hash(key);
                }

                HashEntry<TKey, TValue> newEntry = new HashEntry<TKey, TValue>(key, value);
                buckets[index].Insert(newEntry);
                count++; //number of entries increases
                return true; //Insertion successful


            }


        }



        //Search function, makes use of Hash, TryFind (from LinkedList class) and CompareKeys
        //Only used to confirm whether a key is already present or not
        public bool Search(TKey key)
        {
            //Calculate bucket index first
            int index = Hash(key);

            //Check if key exists
            bool exists;

            //out _ discards the out parameter, we don't need the value here, we simply check if it's present or not
            exists = buckets[index].TryFind(key, CompareKeys, out _);

            if (exists)
            {
                return true;
            }

            return false;

        }


        //Function to retrieve the value associated with a key
        //This time we search AND retrieve the value rather than just confirming existence
        public bool TryGetValue(TKey key, out TValue value)
        {
            //Calculate bucket index
            int index = Hash(key);

            //Create HashEntry object to store matching entry if found
            HashEntry<TKey, TValue> entry;
            //Check if key exists
            bool exists;
            exists = buckets[index].TryFind(key, CompareKeys, out entry);

            //Key exists, therefore retrieve the value and store it in value
            if (exists)
            {
                value = entry.GetValue();
                return true;
            }

            //Otherwise key doesn't exist, assign default value to value and return false
            value = default(TValue);
            return false;
        }


        //Function to update a value associated with a key
        public bool Update(TKey key, TValue newValue)
        {
            //Calculate bucket index
            int index = Hash(key);

            //Create a HashEntry object to store the matching entry if found
            HashEntry<TKey, TValue> entry;

            //Check if key exists
            bool exists;
            exists = buckets[index].TryFind(key, CompareKeys, out entry);

            //if exists then update the value using HashEntry's SetValue
            if (exists)
            {
                entry.SetValue(newValue);
                return true;
            }
            //Else return false
            return false;
        }


        //Deleting a value associated to a key
        public bool Delete(TKey key)
        {
            //Calculate bucket index
            int index = Hash(key);

            //Call LinkedList's DeleteByKey function, it returns a bool
            if (buckets[index].DeleteByKey(key, CompareKeys))
            {
                //Deletion successful
                count--; //number of entries decreases
                return true;
            }
            //Deletion unsuccesful
            return false;
        }


        //Traversal mechanism function, similar to the ForEach function in LinkedList class
        //Reuse the LinkedList's ForEach function to traverse the entire hash table and perform a supplied action
        //Iterate through buckets and perform supplied action on each linked list inside
        // The supplied action must not structurally modify this collection during traversal (method contract)
        public void ForEach(Action<HashEntry<TKey, TValue>> action)
        {
            //Making sure that supplied action is not null, argument validation for the method
            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            //Call each bucket's ForEach method and pass the supplied action
            for (int i = 0; i < buckets.Length; i++)
            {
                buckets[i].ForEach(action);
            }
        }


        //Method to obtain all values inside the table and store them in an array
        //Will be useful to retrieve data and populate forms later on
        //Makes use of a local function (function inside of another function)
        public TValue[] GetAllValues()
        {
            //Initialise array with size equal to the number of entries
            TValue[] values = new TValue[count];

            int index = 0;

            //Local function
            void CopyValue(HashEntry<TKey, TValue> entry)
            {
                //Fetch the value of an entry and store it in the current index of the array
                values[index] = entry.GetValue();
                index++;
            }

            //Call ForEach method and supply the local function CopyValue as action
            ForEach(CopyValue);

            //Return the array at the end
            return values;

        }


        //Method that calculates the load factor of the table
        public double GetLoadFactor()
        {
            return (double)count / capacity;
        }


        //Method to obtain the current capacity of the hash table
        public int GetCapacity()
        {
            return capacity;
        }


        //Method to resize the hash table if load factor threshold is exceeded
        //Reusing the traversal mechanism in ForEach to access every existing entry during resizing
        //Using a local function to have access to the new bucket array and new capacity as well
        private void Resize()
        {
            int newCapacity;

            newCapacity = checked(capacity * 2);  //Checked throws an exception in case of integer overflow

            //Create new bucket using the new capacity
            LinkedList<HashEntry<TKey, TValue>>[] newBuckets = new LinkedList<HashEntry<TKey, TValue>>[newCapacity];

            //Initialise a linked list object in each bucket
            for (int i = 0; i < newCapacity; i++)
            {
                newBuckets[i] = new LinkedList<HashEntry<TKey, TValue>>();
            }

            //Local function to rehash each existing value's key and redistribute it in the resized hash table
            void RehashEntry(HashEntry<TKey, TValue> entry)
            {
                int index = Hash(entry.GetKey(), newCapacity);  //Calculate new bucket index

                //Place entry in corresponding bucket
                newBuckets[index].Insert(entry);
            }

            //Using ForEach to traverse all existing entries and apply RehashEntry to them
            //Basically redistributing all entries in the resized table
            ForEach(RehashEntry);

            //Replacing the original bucket array with the new one
            buckets = newBuckets;
            capacity = newCapacity;
        }



        //Method to remove all entries from a hash table
        //Uses the LinkedList class's Clear method to empty each bucket
        public void Clear()
        {
            for (int i = 0; i < buckets.Length; i++)
            {
                buckets[i].Clear();

            }

            //Reset the entry counter
            count = 0;
        }


    }
}
