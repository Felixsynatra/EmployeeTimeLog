using System;
using System.Collections.Generic;
using System.Linq;

namespace EmployeeTimeTrackingSystem
{
    // Abstract class for mathematical computations (per requirement)
    public abstract class TimeCalculator
    {
        public abstract double CalculateTotalHours(DateTime timeIn, DateTime timeOut);
        public abstract (string note, string details) GenerateNote(double totalHours);
    }

    // Concrete implementation of TimeCalculator
    public class WorkHoursCalculator : TimeCalculator
    {
        private const double EXPECTED_HOURS = 9.0;

        public override double CalculateTotalHours(DateTime timeIn, DateTime timeOut)
        {
            TimeSpan duration = timeOut - timeIn;
            return Math.Round(duration.TotalHours, 2);
        }

        public override (string note, string details) GenerateNote(double totalHours)
        {
            if (Math.Abs(totalHours - EXPECTED_HOURS) < 0.01)
                return (string.Empty, string.Empty);

            if (totalHours < EXPECTED_HOURS)
            {
                double hoursLeft = EXPECTED_HOURS - totalHours;
                return ("Early Out", $"Hours left: {hoursLeft:F2} hours");
            }
            else
            {
                double extraHours = totalHours - EXPECTED_HOURS;
                return ("Overtime", $"Hours extended: {extraHours:F2} hours");
            }
        }
    }

    // Employee class with encapsulation
    public class Employee
    {
        public string EmployeeNumber { get; private set; }
        public string EmployeeName { get; set; }
        public string OfficeLocation { get; private set; }

        public Employee(string employeeNumber, string employeeName, string officeLocation)
        {
            EmployeeNumber = employeeNumber;
            EmployeeName = employeeName;
            OfficeLocation = officeLocation;
        }
    }

    // TimeLog class for a single time record
    public class TimeLog
    {
        public DateTime TimeIn { get; set; }
        public DateTime? TimeOut { get; set; }
        public TimeSpan? TotalHours { get; set; }
        public string Note { get; set; }
        public string NoteDetails { get; set; }

        public TimeLog(DateTime timeIn)
        {
            TimeIn = timeIn;
            TimeOut = null;
            TotalHours = null;
            Note = string.Empty;
            NoteDetails = string.Empty;
        }

        public void SetTimeOut(DateTime timeOut, TimeCalculator calculator)
        {
            TimeOut = timeOut;
            TotalHours = TimeSpan.FromHours(calculator.CalculateTotalHours(TimeIn, timeOut));
            var (note, details) = calculator.GenerateNote(TotalHours.Value.TotalHours);
            Note = note;
            NoteDetails = details;
        }
    }

    // Main system class
    public class TimeTrackingSystem
    {
        // Dictionary: Employee Number -> List of TimeLogs
        private Dictionary<string, List<TimeLog>> employeeTimeRecords = new Dictionary<string, List<TimeLog>>();
        private Dictionary<string, Employee> employees = new Dictionary<string, Employee>();
        private WorkHoursCalculator calculator = new WorkHoursCalculator();

        // Time zone mappings
        private readonly Dictionary<string, TimeZoneInfo> timeZones = new Dictionary<string, TimeZoneInfo>
        {
            { "Philippines", TimeZoneInfo.FindSystemTimeZoneById("Singapore Standard Time") }, // Philippines uses UTC+8
            { "United States", TimeZoneInfo.FindSystemTimeZoneById("Eastern Standard Time") }, // US Eastern Time
            { "India", TimeZoneInfo.FindSystemTimeZoneById("India Standard Time") }
        };

        public void AddEmployee(string empNumber, string empName, string officeLocation)
        {
            if (!employees.ContainsKey(empNumber))
            {
                employees[empNumber] = new Employee(empNumber, empName, officeLocation);
                employeeTimeRecords[empNumber] = new List<TimeLog>();
                Console.WriteLine($"Employee {empName} added successfully.");
            }
            else
            {
                Console.WriteLine("Employee number already exists.");
            }
        }

        public void ClockIn(string empNumber, string officeLocation)
        {
            if (!employees.ContainsKey(empNumber))
            {
                Console.WriteLine("Employee not found. Please register first.");
                return;
            }

            var employee = employees[empNumber];
            if (employee.OfficeLocation != officeLocation)
            {
                Console.WriteLine($"Warning: Employee's registered location is {employee.OfficeLocation}, but clocking in from {officeLocation}. Using {officeLocation} time zone.");
            }

            // Get current time in the specified time zone
            DateTime utcNow = DateTime.UtcNow;
            TimeZoneInfo targetZone = timeZones[officeLocation];
            DateTime localTime = TimeZoneInfo.ConvertTimeFromUtc(utcNow, targetZone);

            var timeLog = new TimeLog(localTime);
            employeeTimeRecords[empNumber].Add(timeLog);

            // Display sample output format
            Console.WriteLine("\n# SAMPLE OUTPUT FOR TIME-IN");
            Console.WriteLine($"Employee Number: {empNumber}");
            Console.WriteLine($"Which office are you located? {officeLocation}");
            Console.WriteLine($"You clocked in at:");
            Console.WriteLine($"Date: {localTime:MM/dd/yy}");
            Console.WriteLine($"Time: {localTime:h:mm:ss tt}");
            Console.WriteLine($"\nEmployee Log:");
            Console.WriteLine($"Name: {employee.EmployeeName}");
            Console.WriteLine($"Location: {officeLocation}");
            Console.WriteLine($"Time-In: {localTime:MM/dd/yy h:mm:ss tt}");
            Console.WriteLine(new string('-', 50));
        }

        public void ClockOut(string empNumber, string officeLocation)
        {
            if (!employeeTimeRecords.ContainsKey(empNumber))
            {
                Console.WriteLine("Employee not found.");
                return;
            }

            var records = employeeTimeRecords[empNumber];
            var activeLog = records.LastOrDefault(r => r.TimeOut == null);
            if (activeLog == null)
            {
                Console.WriteLine("No active time-in record found. Please clock in first.");
                return;
            }

            DateTime utcNow = DateTime.UtcNow;
            TimeZoneInfo targetZone = timeZones[officeLocation];
            DateTime localTime = TimeZoneInfo.ConvertTimeFromUtc(utcNow, targetZone);

            activeLog.SetTimeOut(localTime, calculator);

            Console.WriteLine($"\n# TIME-OUT RECORD");
            Console.WriteLine($"Employee Number: {empNumber}");
            Console.WriteLine($"Time Out: {localTime:MM/dd/yy h:mm:ss tt}");
            Console.WriteLine($"Total Hours: {activeLog.TotalHours.Value.TotalHours:F2} hours");
            if (!string.IsNullOrEmpty(activeLog.Note))
                Console.WriteLine($"Note: {activeLog.Note}. {activeLog.NoteDetails}");
            Console.WriteLine(new string('-', 50));
        }

        public void DisplayAllRecords()
        {
            Console.WriteLine("\n========== EMPLOYEE TIMEIN-TIMEOUT RECORD ==========");
            foreach (var empRecord in employeeTimeRecords)
            {
                var employee = employees[empRecord.Key];
                foreach (var log in empRecord.Value)
                {
                    Console.WriteLine($"Employee Number: {employee.EmployeeNumber}");
                    Console.WriteLine($"Employee Name: {employee.EmployeeName}");
                    Console.WriteLine($"Office Location: {employee.OfficeLocation}");
                    Console.WriteLine($"Time In: {log.TimeIn:MM/dd/yy h:mm:ss tt}");
                    if (log.TimeOut.HasValue)
                    {
                        Console.WriteLine($"Time Out: {log.TimeOut.Value:MM/dd/yy h:mm:ss tt}");
                        Console.WriteLine($"Total Number of Hours: {log.TotalHours.Value.TotalHours:F2}");
                        if (!string.IsNullOrEmpty(log.Note))
                            Console.WriteLine($"Note: {log.Note}. {log.NoteDetails}");
                    }
                    else
                    {
                        Console.WriteLine("Time Out: Not yet clocked out");
                    }
                    Console.WriteLine(new string('-', 40));
                }
            }
        }
    }

    class Program
    {
        static void Main(string[] args)
        {
            TimeTrackingSystem system = new TimeTrackingSystem();
            bool running = true;

            // Pre-add an employee matching the sample
            system.AddEmployee("1010101", "John Doe", "India");

            while (running)
            {
                Console.WriteLine("\n=== TIME TRACKING SYSTEM ===");
                Console.WriteLine("1. Add New Employee");
                Console.WriteLine("2. Clock In");
                Console.WriteLine("3. Clock Out");
                Console.WriteLine("4. Display All Records");
                Console.WriteLine("5. Exit");
                Console.Write("Select option: ");

                string choice = Console.ReadLine();

                switch (choice)
                {
                    case "1":
                        Console.Write("Enter Employee Number: ");
                        string empNum = Console.ReadLine();
                        Console.Write("Enter Employee Name: ");
                        string empName = Console.ReadLine();
                        Console.Write("Enter Office Location (Philippines/United States/India): ");
                        string location = Console.ReadLine();
                        if (new[] { "Philippines", "United States", "India" }.Contains(location))
                            system.AddEmployee(empNum, empName, location);
                        else
                            Console.WriteLine("Invalid location. Please choose from: Philippines, United States, India");
                        break;

                    case "2":
                        Console.Write("Enter Employee Number: ");
                        string empNumIn = Console.ReadLine();
                        Console.Write("Enter Office Location (Philippines/United States/India): ");
                        string locIn = Console.ReadLine();
                        if (new[] { "Philippines", "United States", "India" }.Contains(locIn))
                            system.ClockIn(empNumIn, locIn);
                        else
                            Console.WriteLine("Invalid location.");
                        break;

                    case "3":
                        Console.Write("Enter Employee Number: ");
                        string empNumOut = Console.ReadLine();
                        Console.Write("Enter Office Location (Philippines/United States/India): ");
                        string locOut = Console.ReadLine();
                        if (new[] { "Philippines", "United States", "India" }.Contains(locOut))
                            system.ClockOut(empNumOut, locOut);
                        else
                            Console.WriteLine("Invalid location.");
                        break;

                    case "4":
                        system.DisplayAllRecords();
                        break;

                    case "5":
                        running = false;
                        Console.WriteLine("Exiting system...");
                        break;

                    default:
                        Console.WriteLine("Invalid option. Please try again.");
                        break;
                }
            }
        }
    }
} 