using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EventManagementSystem
{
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
            while (current.GetNext() != null)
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

            while (current.GetNext() != null)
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
                return false;
            }

            Node<T> current = head;
            bool found = false;

            //Traverse the list and search for the value
            while (current != null && found == false)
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
            //Arugument validation, checking to make sure that the comparer method is supplied
            if (comparer == null)
            {
                throw new ArgumentNullException(nameof(comparer));
            }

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
            //Argument validation, checking to make sure that the comparer method is supplied
            if (comparer == null)
            {
                throw new ArgumentNullException(nameof(comparer));
            }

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

        //Function which provides a reusable traversal mechanism
        //We can use it to perform different operations on all stored elements of the linked list
        //Display already has a traversal mechanism but that is simple to display contents
        //Action delegate used here, action delegate does not return a value, it simply performs an action
        // The supplied action must not structurally modify this collection during traversal (method contract)
        public void ForEach(Action<T> action)
        {
            //exception handling: make sure that an action is supplied
            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            //Start traversal from beginning of the list
            Node<T> current = head;

            while (current != null)
            {
                //Perform the supplied action on each node
                action(current.GetData());

                //Move to the next node
                current = current.GetNext();
            }
        }


        //Method to remove all nodes from a linked list
        public void Clear()
        {
            //Setting head to null automatically empties a list
            //No need to traverse the whole list and remove each node individually
            head = null;
        }


    }
}
