
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EventManagementSystem
{
    //Entity class representing the Venues table
    public class VenueModel
    {
        //Declaring the fields
        private readonly int venueId;
        private string name;
        private string location;
        private int capacity;

        private bool isActive;



        //Constructors, making use of constructor chaining here
        //This is to avoid duplicating initialisation and validation logic
        //When reading a record from the table, the primary key will already be provided
        //However when creating a new record on the frontend, there will be no primary key provided yet by the table
        //Therefore we set it to a default value of 0
        //Constructors also make use of the setters to input values
        public VenueModel(string name, string location, int capacity)
        {
            //Initialise venueId to 0 (represents a new venue that hasn't yet been written to the db)
            venueId = 0;

            //Call the setters to assign values to the other variables
            SetName(name);
            SetLocation(location);
            SetCapacity(capacity);
            SetIsActive(true);
        }

        //Second constructor for existing venues in the db (already has a venue ID)
        public VenueModel(int venueId, string name, string location, int capacity, bool isActive)
            : this(name, location, capacity) //Calling the first constructor to the second one
        {
            //Check if venueId is greater than 0
            if (venueId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(venueId), "ID must be greater than 0");
            }

            //Else assign the venue ID
            this.venueId = venueId;
            //Assign the activation status from the database
            SetIsActive(isActive);
        }



        //Getters
        public int GetVenueId()
        {
            return venueId;
        }

        public string GetName()
        {
            return name;
        }

        public string GetLocation()
        {
            return location;
        }

        public int GetCapacity()
        {
            return capacity;
        }

        public bool GetIsActive()
        {
            return isActive;
        }


        //Setters, with validation
        public void SetName(string name)
        {
            
            //Check if name is null and throw exception
            if (name == null)
            {
                throw new ArgumentNullException(nameof(name));
            }

            //Trim any leading and trailing whitspace
            name = name.Trim();

            //Check if name is empty string
            if (name.Length == 0)
            {
                throw new ArgumentException("Name cannot be empty.", nameof(name));
            }

            //Check if name does not have more than 100 characters
            if (name.Length > 100)
            {
                throw new ArgumentException("Name cannot be more than 100 characters", nameof (name));
            }

            this.name = name;

        }

        public void SetLocation(string location)
        {
            
            //Check if location is null and throw exception
            if (location == null)
            {
                throw new ArgumentNullException(nameof(location));
            }

            //Trim any leading and trailing whitspace
            location = location.Trim();

            //Check if location is empty string
            if (location.Length == 0)
            {
                throw new ArgumentException("Location cannot be empty.", nameof(location));
            }

            //Check if location does not have more than 100 characters
            if (location.Length > 100)
            {
                throw new ArgumentException("Location cannot be more than 100 characters.", nameof(location));
            }

            this.location = location;

        }

        public void SetCapacity(int capacity)
        {
            //Check if capacity is zero or negative and throw exception
            if (capacity <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity), "Capacity must be greater than zero");
            }

            this.capacity = capacity;
        }

        public void SetIsActive(bool isActive)
        {
            this.isActive = isActive;
        }



    }
}
