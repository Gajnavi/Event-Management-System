using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EventManagementSystem
{
    public class VendorModel
    {
        private readonly int vendorId;
        private string companyName;
        private string serviceType;

        private string serviceDescription; //Specifies the service when ServiceType is Other
        private string contactName;
        private string phone;
        private string email;
        private bool isActive;


        //Constructors, making use of constructor chaining here
        //This is to avoid duplicating initialisation and validation logic
        //When reading a record from the table, the primary key will already be provided
        //However when creating a new record on the frontend, there will be no primary key provided yet by the table
        //Therefore we set it to a default value of 0, initialising IsActive to True as well
        //Constructors also make use of the setters to input values
        public VendorModel(string companyName, string serviceType, string serviceDescription, string contactName, string phone, string email)
        {
            //Initialise vendor id to 0, represents a new vendor that hasn't been written to the db yet
            vendorId = 0;

            //Call the setters to assign values to other variables
            //SetIsActive takes True as parameter as a newly created vendor is assumed to be active
            SetCompanyName(companyName);
            SetServiceType(serviceType);
            SetServiceDescription(serviceDescription);
            SetContactName(contactName);
            SetPhone(phone);
            SetEmail(email);
            SetIsActive(true);
        }

        //Second constructor for existing values in the db
        //IsActive is overidden here with the its value from the db, therefore we call SetIsActive once more
        public VendorModel(int vendorId, string companyName, string serviceType, string serviceDescription, string contactName, string phone, string email, bool isActive)
            : this (companyName, serviceType, serviceDescription, contactName, phone, email)
        {
            //Check if vendorId is greater than 0
            if (vendorId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(vendorId), "ID must be greater than 0");
            }

            //Else assign the vendor id
            this.vendorId = vendorId;

            //Call SetIsActive with parameter from the db
            SetIsActive (isActive);

        }

        //Getters
        public int GetVendorId()
        {
            return vendorId;
        }

        public string GetCompanyName()
        {
            return companyName;
        }

        public string GetServiceType()
        {
            return serviceType;
        }

        public string GetServiceDescription()
        {
            return serviceDescription;
        }


        public string GetContactName()
        {
            return contactName;
        }

        public string GetPhone()
        {
            return phone;
        }

        public string GetEmail()
        {
            return email;
        }

        public bool GetIsActive()
        {
            return isActive;
        }

        //Setters, with validation where possible
        //Strict phone formatting, email formatting and service type restrictions are deferred pending confirmation on business rules
        //Any business rules concerning who can deactivate or reactivate a vendor will be handled outside the entity class
        public void SetCompanyName(string companyName)
        {
            //check if company name is null
            if (companyName == null)
            {
                throw new ArgumentNullException(nameof(companyName));
            }

            //Trim any leading and trailing whitspace
            companyName = companyName.Trim();

            //Check if company name is empty string
            if (companyName.Length == 0)
            {
                throw new ArgumentException("Company name cannot be empty.", nameof(companyName));
            }

            //Check if company name does not have more than 100 characters
            if (companyName.Length > 100)
            {
                throw new ArgumentException("Company name cannot be more than 100 characters", nameof(companyName));
            }

            this.companyName = companyName;
        }

        public void SetServiceType(string serviceType)
        {
            //check if serviceType is null
            if (serviceType == null)
            {
                throw new ArgumentNullException(nameof(serviceType));
            }

            //Trim any leading and trailing whitspace
            serviceType = serviceType.Trim();

            //Check if serviceType is empty string
            if (serviceType.Length == 0)
            {
                throw new ArgumentException("Service type cannot be empty.", nameof(serviceType));
            }

            //Check if serviceType does not have more than 30 characters
            if (serviceType.Length > 30)
            {
                throw new ArgumentException("Service type cannot be more than 30 characters", nameof(serviceType));
            }

            this.serviceType = serviceType;
        }

        public void SetServiceDescription(string serviceDescription)
        {
            if (string.IsNullOrWhiteSpace(serviceDescription))
            {
                this.serviceDescription = null;
                return;
            }

            serviceDescription = serviceDescription.Trim();

            if (serviceDescription.Length > 100)
            {
                throw new ArgumentException(
                    "Service description cannot exceed 100 characters",
                    nameof(serviceDescription));
            }

            this.serviceDescription = serviceDescription;
        }

        //Contact name can be null, it is an optional field
        public void SetContactName(string contactName)
        {
            //Check if contactName is null or whitespace
            if (string.IsNullOrWhiteSpace(contactName))
            {
                this.contactName = null;  //Assign null to contactName
                return;
            }

            //Trim any leading and trailing whitspace
            contactName = contactName.Trim();

            //Check if contactName does not have more than 100 characters
            if (contactName.Length > 100)
            {
                throw new ArgumentException("Contact name cannot be more than 100 characters", nameof(contactName));
            }

            this.contactName = contactName;
        }


        //Phone can be null, it is an optional field
        public void SetPhone(string phone)
        {
            //Check if phone is null or whitespace
            if (string.IsNullOrWhiteSpace(phone))
            {
                this.phone = null;  //Assign null to phone
                return;
            }

            //Trim any leading and trailing whitspace
            phone = phone.Trim();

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

        public void SetIsActive(bool isActive)
        {
            this.isActive = isActive;
        }

    }
}
