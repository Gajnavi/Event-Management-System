
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace EventManagementSystem
{
    internal class Program
    {
        //NODE CLASS
        public class Node<T>
        {
            //Variables, one for the data and one for the next node reference
            private T data;
            private Node<T> next;

            //Constructor
            public Node(T data)
            {
                this.data = data;
                this.next = null;
            }

            //Getters and Setters
            public T GetData()
            {
                return data;
            }

            public void SetData(T data)
            {
                this.data = data;
            }

            public Node<T> GetNext()
            {
                return next;
            }

            public void SetNext(Node<T> next)
            {
                this.next = next;
            }

        }

        //LINKED LIST CLASS
        public class LinkedList<T>
        {
            //One variable, representing the first node in the list
            private Node<T> head;

            //Constructor
            public LinkedList()
            {
                head = null;
            }

            //Inserting entry into linked list
            public void Insert(T data)
            {
                //Create new node object
                Node<T> newNode = new Node<T>(data);

                //If it is the first element in the linked list, new node is the head
                if (head == null)
                {
                    head = newNode;
                    return;
                }

                //Else current is set to the head and used to determine what the last node in the list currently is
                Node<T> current = head;

                //Loop through all nodes until reaching the last in the list
                while (current.GetNext()!= null)
                {
                    current = current.GetNext();
                }

                //New node is stored after the current last node in the list
                current.SetNext(newNode);
            }

            //Displaying all elements of the linked list
            public void Display()
            {
                //If there is no head, list is empty
                if (head == null)
                {
                    Console.WriteLine("List is empty!");
                    return;
                }

                //Else traverse list using current and print each object's data
                Node<T> current = head;

                while (current.GetNext()!= null)
                {
                    Console.WriteLine($"{current.GetData()}");
                    current = current.GetNext();
                }
                //We are left with the last element when exiting loop, so print that as well
                Console.WriteLine($"{current.GetData()}");
            }

            //Searching a linked list
            public bool Search(T data)
            {
                //If there is no head, list is empty
                if (head == null)
                {
                    Console.WriteLine("List is empty!");
                    return false;
                }

                Node<T> current = head;
                bool found = false;

                //Traverse the list and search for the value
                while (current!= null && found == false)
                {
                    //Using EqualityComparer since data can be of any type
                    if (EqualityComparer<T>.Default.Equals(current.GetData(), data))
                    {
                        found = true;
                       
            
                    }
                    else
                    {
                        current = current.GetNext();
                    }
                }

                return found;

            }


            //Function used to find HashEntry objects only using a key value
            //Cannot use existing search function for this purpose
            //public T Find(Predicate<T> condition)
            //{
            //    Node<T> current = head;

            //    while (current != null)
            //    {
            //        if (condition(current.GetData()))
            //        {
            //            return current.GetData();
            //        }

            //        current = current.GetNext();
            //    }

                //No match handling to be implemented

            //}


            //Refined version of the Find method, returns both the value and a bool to indicate if found
            //public bool TryFind(Predicate<T> condition, out T result)
            //{
            //    Node<T> current = head;

            //    while (current != null)
            //    {
            //        if (condition(current.GetData()))
            //        {
            //            result = current.GetData();
            //            return true;

            //        }

            //        current = current.GetNext();
            //    }

                //If not found in list, return the default value of T and false
            //    result = default(T);
            //    return false;
            //}


            //Refined version of TryFind method, HashTable class provides the key comparison logic
            //TryFind provides the linked list traversal logic, combine both, more efficient this way
            //CompareKeys method in HashTable class acts as the comparer function here using a Func delegate
            public bool TryFind<TKey>(TKey key, Func<T, TKey, bool> comparer, out T result)
            {
                Node<T> current = head;

                while (current != null)
                {
                    //comparer will retrieve the key from the specific node and compare it to the key we're looking for
                    if (comparer(current.GetData(), key))
                    {
                        result = current.GetData();
                        return true;
                    }

                    current = current.GetNext();
                }

                //If not found in list, result is default value and we return false
                result = default(T);
                return false;

            }


            
            //Deleting an element
            public bool Delete(T data)
            {
                //Empty list, therefore return false
                if (head == null)
                {
                    return false;
                }

                //Value to be deleted is found at the start, simply move starting point to next value
                //head.GetData() == data
                else if (EqualityComparer<T>.Default.Equals(head.GetData(), data))
                {
                    head = head.GetNext();
                    return true;
                }

                //Traverse list and keep reference of previous node
                else
                {
                    Node<T> previous = head;
                    Node<T> current = head.GetNext();

                    //Looping through list until either object is found or reach end of list
                    //current.GetData() != data
                    while (current != null && !EqualityComparer<T>.Default.Equals(current.GetData(), data))
                    {
                        previous = current;
                        current = current.GetNext();
                    }

                    //Reached end of list, therefore value not found, therefore cannot be deleted
                    if (current == null)
                    {
                        return false;
                    }

                    //Value found, therefore previous value directly bypasses value to be deleted and references the next value after
                    previous.SetNext(current.GetNext());
                    return true;

                }
            }


            //Refined Delete function, allows us to delete a HashEntry using a supplied key
            //We'll use this function to delete elements from our HashTable
            // Deletes a node by comparing its stored data against a supplied key.
            // The caller provides the comparison method using a Func delegate.
            public bool DeleteByKey<TKey>(TKey key, Func<T, TKey, bool> comparer)
            {
                //Empty list, therefore return false
                if (head == null)
                {
                    return false;
                }

                //Value to be deleted is found at the start, simply move starting point to next value
                //head.GetData() == data
                else if (comparer(head.GetData(), key))
                {
                    head = head.GetNext();
                    return true;
                }

                //Traverse list and keep reference of previous node
                else
                {
                    Node<T> previous = head;
                    Node<T> current = head.GetNext();

                    //Looping through list until either object is found or reach end of list
                    //current.GetData() != data
                    while (current != null && !comparer(current.GetData(), key))
                    {
                        previous = current;
                        current = current.GetNext();
                    }

                    //Reached end of list, therefore value not found, therefore cannot be deleted
                    if (current == null)
                    {
                        return false;
                    }

                    //Value found, therefore previous value directly bypasses value to be deleted and references the next value after
                    previous.SetNext(current.GetNext());
                    return true;

                }

            }


        }




        //HASH TABLE CLASS, represents a prototype version of the hash table
        //public class HashTable
        //{
        //    private LinkedList<int>[] buckets;
        //    private int capacity;

            //Constructor
            //public HashTable(int capacity)
            //{
            //    this.capacity = capacity;

            //    //Creating an array of linked lists based on the capacity
            //    buckets = new LinkedList<int>[capacity];

            //    for (int i = 0; i < capacity; i++)
            //    {
            //        buckets[i] = new LinkedList<int>();
            //    }

            //}

            //Creating a simple hash function
            //public int Hash(int key)
            //{
            //    return key % capacity;
            //}

            //Function to insert data in hash table, makes use of the LinkedList's insert function as well
            //public void Insert(int key)
            //{
            //    int index = Hash(key);
            //    buckets[index].Insert(key);
            //}

            //Function to search for value in hash table, makes use of LinkedList search function
            //public bool Search(int key)
            //{
            //    int index = Hash(key);
            //    return buckets[index].Search(key);
            //}

            //Function to delete a value in hash table, makes use of LinkedList delete function
            //public bool Delete(int key)
            //{
            //    int index = Hash(key);
            //    return buckets[index].Delete(key);
            //}




        //ACTUAL HASH TABLE CLASS, can now handle key-value pairs
        public class HashTable<TKey, TValue>
        {
            private LinkedList<HashEntry<TKey, TValue>>[] buckets;
            private int capacity;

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


                this.capacity = capacity;
                //Creating an array of linked lists based on the capacity
                buckets = new LinkedList<HashEntry<TKey, TValue>>[capacity];

                //Filling each bucket with a LinkedList object
                for (int i = 0; i < capacity; i++)
                {
                    buckets[i] = new LinkedList<HashEntry<TKey, TValue>>();
                }
            }

            //Hashing algorithm function
            //Uses GetHashCode to generate an integer and uses uint to make sure the integer is not negative
            //Private since hashing is an internal operation
            private int Hash(TKey key)
            {
                //Make sure the key is not null
                if (object.ReferenceEquals(key, null))
                {
                    throw new ArgumentNullException(nameof(key));
                }

                //Generate hash code, uint make sure no negative ints
                uint hashCode = unchecked((uint)key.GetHashCode());

                //Convert generated hash code into an appropirate bucket index
                int index = (int)(hashCode % (uint)capacity);

                return index;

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
                    HashEntry<TKey, TValue> newEntry = new HashEntry<TKey, TValue>(key, value);
                    buckets[index].Insert(newEntry);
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
                    return true;
                }
                //Deletion unsuccesful
                return false;
            }

        }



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


        static void Main(string[] args)
        {
            //LinkedList numbers = new LinkedList();

            //numbers.Insert(10);
            //numbers.Insert(20);
            //numbers.Insert(30);

            //numbers.Display()

            //Console.WriteLine(numbers.Search(20));
            //Console.WriteLine(numbers.Search(50));

            //LinkedList<string> fruits = new LinkedList<string>();

            //fruits.Insert("Apple");
            //fruits.Insert("Banana");
            //fruits.Insert("Cherry");
            //fruits.Insert("Mango");



            //fruits.Delete("Banana");

            //fruits.Display();

            //HashTable table = new HashTable(7);

            //table.Insert(15);
            //table.Insert(29);
            //table.Insert(24);
        }
        
    }
}
