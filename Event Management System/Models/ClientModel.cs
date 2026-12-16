using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace EventManagementSystem
{
    public class ClientModel
    {
        private readonly int clientId;
        private string fullName;
        private string phone;
        private string email;
        private string address;
        private string clientType;

        //Constructors, making use of constructor chaining here
        //This is to avoid duplicating initialisation and validation logic
        //When reading a record from the table, the primary key will already be provided
        //However when creating a new record on the frontend, there will be no primary key provided yet by the table
        //Therefore we set it to a default value of 0
        //Constructors also make use of the setters to input values
        public ClientModel(string fullName, string phone, string email, string address, string clientType)
        {
            //Initialise client ID to 0 (represents a new Client that hasn't been written to the db yet)
            clientId = 0;

            //Call the setters to assign values to the other variables
            SetFullName(fullName);
            SetPhone(phone);
            SetEmail(email);
            SetAddress(address);
            SetClientType(clientType);
        }

        //Second constructor for existing values in the db (already has client ID)
        public ClientModel(int clientId, string fullName, string phone, string email, string address, string clientType)
            : this(fullName, phone, email, address, clientType)
        {
            //Check if clientId is greater than 0
            if (clientId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(clientId), "ID must be greater than 0");
            }

            //Else assign the client ID
            this.clientId = clientId;
        }



        //Getters
        public int GetClientId()
        {
            return clientId;
        }

        public string GetFullName()
        {
            return fullName;
        }

        public string GetPhone()
        {
            return phone;
        }

        public string GetEmail()
        {
            return email;
        }

        public string GetAddress()
        {
            return address;
        }

        public string GetClientType()
        {
            return clientType;
        }

        //Setters, with validation where possible
        //Phone and ClientType partial validation deferred since format not yet confirmed
        //Should phone have a specific code? Will client type include other options than "Individual" or "Corporate"?
        public void SetFullName(string fullName)
        {
            //check if full name is null
            if (fullName == null)
            {
                throw new ArgumentNullException(nameof(fullName));
            }

            //Trim any leading and trailing whitspace
            fullName = fullName.Trim();

            //Check if full name is empty string
            if (fullName.Length == 0)
            {
                throw new ArgumentException("Full name cannot be empty.", nameof(fullName));
            }

            //Check if full name does not have more than 100 characters
            if (fullName.Length > 100)
            {
                throw new ArgumentException("Full name cannot be more than 100 characters", nameof(fullName));
            }

            this.fullName = fullName;
        }


        public void SetPhone(string phone)
        {
            //check if phone is null
            if (phone == null)
            {
                throw new ArgumentNullException(nameof(phone));
            }

            //Trim any leading and trailing whitspace
            phone = phone.Trim();

            //Check if phone is empty string
            if (phone.Length == 0)
            {
                throw new ArgumentException("Phone cannot be empty.", nameof(phone));
            }

            //Check if phone does not have more than 20 characters
            if (phone.Length > 20)
            {
                throw new ArgumentException("Phone cannot be more than 20 characters", nameof(phone));
            }

            this.phone = phone;
        }


        //Email can be null, it is an optional field
        public void SetEmail(string email)
        {
            //Check if email is null or whitespace
            if (string.IsNullOrWhiteSpace(email))
            {
                this.email = null;  //Assign null to email
                return;
            }

            //Trim any leading and trailing whitspace
            email = email.Trim();

            //Check if email does not have more than 100 characters
            if (email.Length > 100)
            {
                throw new ArgumentException("Email cannot be more than 100 characters", nameof(email));
            }

            this.email = email;
        }

        //Address can be null, it is an optional field
        //Therefore same approach as SetEmail
        public void SetAddress(string address)
        {
            //Check if address is null or whitespace
            if (string.IsNullOrWhiteSpace(address))
            {
                this.address = null;  //Assign null to address
                return;
            }

            //Trim any leading and trailing whitspace
            address = address.Trim();

            //Check if address does not have more than 200 characters
            if (address.Length > 200)
            {
                throw new ArgumentException("Address cannot be more than 200 characters", nameof(address));
            }

            this.address = address;
        }


        public void SetClientType(string clientType)
        {
            //check if client type is null
            if (clientType == null)
            {
                throw new ArgumentNullException(nameof(clientType));
            }

            //Trim any leading and trailing whitspace
            clientType = clientType.Trim();

            //Check if client type is empty string
            if (clientType.Length == 0)
            {
                throw new ArgumentException("Client type cannot be empty.", nameof(clientType));
            }

            //Check if client type does not have more than 20 characters
            if (clientType.Length > 20)
            {
                throw new ArgumentException("Client type cannot be more than 20 characters", nameof(clientType));
            }

            this.clientType = clientType;
        }


    }
}
