using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EventManagementSystem
{
    public class StaffModel
    {
        private readonly int staffId;
        private string staffName;
        private string role;
        private string email;
        private string username;
        private string passwordHash;
        private bool isActive;
        private int failedLoginAttempts;
        private DateTime? lockoutUntil;  //Nullable value type hence the question mark
        private bool mustChangePassword; //Indicates whether the staff member must change their password upon next login


        //Constructors, making use of constructor chaining here
        //This is to avoid duplicating initialisation and validation logic
        //When reading a record from the table, the primary key will already be provided
        //However when creating a new record on the frontend, there will be no primary key provided yet by the table
        //Therefore we set it to a default value of 0, initialising IsActive to True as well
        //Initialising failedLoginAttempts to 0 and lockoutUntil to null
        public StaffModel(string staffName, string role, string email, string username, string passwordHash)
        {
            //Initialise staffId to 0, representing a new staff that hasn't been written to the db yet
            staffId = 0;

            //Call the setters to assign values to the other variables
            SetStaffName(staffName);
            SetRole(role);
            SetEmail(email);
            SetUsername(username);
            SetPasswordHash(passwordHash);
            SetIsActive(true);  //IsActive assigned a default value of true
            SetFailedLoginAttempts(0); //FailedLoginAttempts assigned a default value of 0
            SetLockoutUntil(null); //LockoutUnitl assigned a deafult value of null
            SetMustChangePassword(true); //MustChangePassword assigned a default value of true
        }

        //Second constructor, for existing Staff records
        //Here we override the default value variables with their actual values from the db
        public StaffModel(int staffId, string staffName, string role, string email, string username, string passwordHash,
            bool isActive, int failedLoginAttempts, DateTime? lockoutUntil, bool mustChangePassword)
            : this(staffName, role, email, username, passwordHash)
        {
            //check if staffId is greater than 0
            if (staffId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(staffId), "ID must be greater than 0");
            }

            //Else assign the staffId
            this.staffId = staffId;

            //Override the default values with their actual values from the db
            SetIsActive(isActive);
            SetFailedLoginAttempts(failedLoginAttempts);
            SetMustChangePassword(mustChangePassword);
            SetLockoutUntil(lockoutUntil);
        }


        //Getters
        public int GetStaffId()
        {
            return staffId;
        }

        public string GetStaffName()
        {
            return staffName;
        }

        public string GetRole()
        {
            return role;
        }

        public string GetEmail()
        {
            return email;
        }

        public string GetUsername()
        {
            return username;
        }

        public string GetPasswordHash()
        {
            return passwordHash;
        }

        public bool GetIsActive()
        {
            return isActive;
        }

        public int GetFailedLoginAttempts()
        {
            return failedLoginAttempts;
        }

        public DateTime? GetLockoutUntil()
        {
            return lockoutUntil;
        }

        public bool GetMustChangePassword()
        {
            return mustChangePassword;
        }

        //Setters with basic validation where possible
        //No max number of login attempts will be enforced yet since that business rule has not been confirmed yet
        //The actual password hashing and hash format validation will be handled in the authentication layer outside the class
        //Determining whether an account is currently locked will also be handled in the authentication layer
        //Role restrictions, email formatting, username formatting, uniqueness checks and account lockout policies not yet implemented (pending business rules confirmation)
        public void SetStaffName(string staffName)
        {
            //check if staffName is null
            if (staffName == null)
            {
                throw new ArgumentNullException(nameof(staffName));
            }

            //Trim any leading and trailing whitspace
            staffName = staffName.Trim();

            //Check if staffName is empty string
            if (staffName.Length == 0)
            {
                throw new ArgumentException("Staff name cannot be empty.", nameof(staffName));
            }

            //Check if staffName does not have more than 100 characters
            if (staffName.Length > 100)
            {
                throw new ArgumentException("Staff name cannot be more than 100 characters", nameof(staffName));
            }

            this.staffName = staffName;
        }

        public void SetRole(string role)
        {
            //check if role is null
            if (role == null)
            {
                throw new ArgumentNullException(nameof(role));
            }

            //Trim any leading and trailing whitspace
            role = role.Trim();

            //Check if role is empty string
            if (role.Length == 0)
            {
                throw new ArgumentException("Role cannot be empty.", nameof(role));
            }

            //Check if role does not have more than 20 characters
            if (role.Length > 20)
            {
                throw new ArgumentException("Role cannot be more than 20 characters", nameof(role));
            }

            this.role = role;
        }

        public void SetEmail(string email)
        {
            //check if email is null
            if (email == null)
            {
                throw new ArgumentNullException(nameof(email));
            }

            //Trim any leading and trailing whitspace
            email = email.Trim();

            //Check if email is empty string
            if (email.Length == 0)
            {
                throw new ArgumentException("Email cannot be empty.", nameof(email));
            }

            //Check if email does not have more than 100 characters
            if (email.Length > 100)
            {
                throw new ArgumentException("Email cannot be more than 100 characters", nameof(email));
            }

            this.email = email;
        }

        public void SetUsername(string username)
        {
            //check if username is null
            if (username == null)
            {
                throw new ArgumentNullException(nameof(username));
            }

            //Trim any leading and trailing whitspace
            username = username.Trim();

            //Check if username is empty string
            if (username.Length == 0)
            {
                throw new ArgumentException("Username cannot be empty.", nameof(username));
            }

            //Check if username does not have more than 50 characters
            if (username.Length > 50)
            {
                throw new ArgumentException("Username cannot be more than 50 characters", nameof(username));
            }

            this.username = username;
        }

        public void SetPasswordHash(string passwordHash)
        {
            //check if passwordHash is null
            if (passwordHash == null)
            {
                throw new ArgumentNullException(nameof(passwordHash));
            }

            //Check if passwordHash is empty string or whitespace
            if (string.IsNullOrWhiteSpace(passwordHash))
            {
                throw new ArgumentException(
                    "Password hash cannot be empty or whitespace.",
                    nameof(passwordHash));
            }

            //Check if passwordHash does not have more than 256 characters
            if (passwordHash.Length > 256)
            {
                throw new ArgumentException("Password hash cannot be more than 256 characters", nameof(passwordHash));
            }

            this.passwordHash = passwordHash;

        }

        public void SetIsActive(bool isActive)
        {
            this.isActive = isActive;
        }

        public void SetFailedLoginAttempts(int failedLoginAttempts)
        {
            //Check if attempts is negative and throw exception
            if (failedLoginAttempts < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(failedLoginAttempts), "Failed login attempts cannot be negative");
            }

            this.failedLoginAttempts = failedLoginAttempts;
        }

        public void SetLockoutUntil(DateTime? lockoutUntil)
        {
            this.lockoutUntil = lockoutUntil;
        }

        public void SetMustChangePassword(bool mustChangePassword)
        {
            this.mustChangePassword = mustChangePassword;
        }


    }
}
