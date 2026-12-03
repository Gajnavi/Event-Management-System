using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EventManagementSystem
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
}
