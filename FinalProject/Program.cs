using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Spectre.Console;

namespace VetClinic
{
    public abstract class Patient
    {
        public int Id;
        public string Name;
        public int Age;
        public string Owner;
        public string Contact;
        public List<string> Vaccinations = new List<string>();

        protected Patient(int id, string name, int age, string owner, string contact)
        {
            Id = id; Name = name; Age = age; Owner = owner; Contact = contact;
        }

        public abstract string Kind();
        public abstract string Extra();
        public abstract string GetSpecies();
        public abstract decimal GetMedicationCharge();
        public abstract string GetSpeciesCheck();

        public string GetSummary()
        {
            string vax = "none";
            if (Vaccinations.Count > 0) { vax = string.Join(", ", Vaccinations); }
            return "[#" + Id + "] " + Name + " (" + GetSpecies() + ", " + Age + " yr) | Owner: " + Owner
                   + " (" + Contact + ") | Vaccinations: " + vax + " | Booster: " + VaccineStatus(DateTime.Today);
        }

        public void AddVaccine(string name, DateTime date)
        {
            Vaccinations.Add(name + " (" + date.ToString("yyyy-MM-dd", Store.Inv) + ")");
        }

        public DateTime LastVaccineDate()
        {
            DateTime last = DateTime.MinValue;
            foreach (string v in Vaccinations)
            {
                int open = v.LastIndexOf('(');
                if (open < 0 || v.Length < open + 12) { continue; }
                DateTime date;
                if (DateTime.TryParseExact(v.Substring(open + 1, 10), "yyyy-MM-dd", Store.Inv, DateTimeStyles.None, out date))
                {
                    if (date > last) { last = date; }
                }
            }
            return last;
        }

        public string VaccineStatus(DateTime today)
        {
            if (Kind() == "Exotic") { return "Not needed"; }
            if (Vaccinations.Count == 0) { return "Never vaccinated"; }
            DateTime last = LastVaccineDate();
            if (last == DateTime.MinValue) { return "No dated record"; }
            int days = (int)(last.AddYears(1).Date - today.Date).TotalDays;
            if (days < 0) { return "OVERDUE by " + (-days) + " days"; }
            if (days <= 30) { return "Due in " + days + " days"; }
            return "Up to date";
        }

        public string ToLine()
        {
            return Kind() + "|" + Id + "|" + Name + "|" + Age + "|" + Owner + "|" + Contact + "|"
                   + string.Join(";", Vaccinations) + "|" + Extra();
        }
    }

    public class Dog : Patient
    {
        public string Breed;
        public double WeightKg;

        public Dog(int id, string name, int age, string owner, string contact, string breed, double weightKg)
            : base(id, name, age, owner, contact)
        { Breed = breed; WeightKg = weightKg; }

        public override string Kind() { return "Dog"; }
        public override string Extra() { return Breed + "|" + WeightKg.ToString(Store.Inv); }
        public override string GetSpecies() { return "Dog"; }
        public override decimal GetMedicationCharge() { return 300m + (decimal)WeightKg * 10m; }
        public override string GetSpeciesCheck() { return "Check weight, joints, teeth, heartworm and parvovirus status."; }
    }

    public class Cat : Patient
    {
        public bool IsIndoor;

        public Cat(int id, string name, int age, string owner, string contact, bool isIndoor)
            : base(id, name, age, owner, contact)
        { IsIndoor = isIndoor; }

        public override string Kind() { return "Cat"; }
        public override string Extra() { return IsIndoor.ToString(); }
        public override string GetSpecies() { return "Cat"; }
        public override decimal GetMedicationCharge()
        {
            if (IsIndoor) { return 250m; }
            return 350m;
        }
        public override string GetSpeciesCheck() { return "Check coat, teeth, fleas/ticks, and FeLV/FIV status."; }
    }

    public class ExoticPet : Patient
    {
        public string AnimalType;

        public ExoticPet(int id, string name, int age, string owner, string contact, string animalType)
            : base(id, name, age, owner, contact)
        { AnimalType = animalType; }

        public override string Kind() { return "Exotic"; }
        public override string Extra() { return AnimalType; }
        public override string GetSpecies() { return "Exotic (" + AnimalType + ")"; }
        public override decimal GetMedicationCharge() { return 600m; }
        public override string GetSpeciesCheck() { return "Specialist exam: check diet, habitat conditions, and species-specific parasites."; }
    }

    public enum ServiceType { Consultation = 1, Checkup, Vaccination, Surgery, Grooming }

    public enum AppointmentStatus { Scheduled, Completed, Cancelled, Treated }

    public class Veterinarian
    {
        public int Id;
        public string Name;
        public string Specialty;
        public string Pin;
        public string SurgerySkill;
        public string License;
        public string Contact;
        public decimal Salary;

        public Veterinarian(int id, string name, string specialty, string pin, string surgerySkill, string license, string contact, decimal salary)
        {
            Id = id; Name = name; Specialty = specialty; Pin = pin; SurgerySkill = surgerySkill;
            License = license; Contact = contact; Salary = salary;
        }

        public bool CanDo(string surgery) { return SurgerySkill == "Both" || SurgerySkill == surgery; }

        public override string ToString() { return "[" + Id + "] Dr. " + Name + " - " + Specialty; }
    }

    public class Staff
    {
        public int Id;
        public string Name;
        public string Role;
        public string Contact;
        public string Shift;
        public decimal Salary;
        public string Pin;

        public Staff(int id, string name, string role, string contact, string shift, decimal salary, string pin)
        { Id = id; Name = name; Role = role; Contact = contact; Shift = shift; Salary = salary; Pin = pin; }

        public string ToLine()
        {
            return Id + "|" + Name + "|" + Role + "|" + Contact + "|" + Shift + "|" + Salary.ToString("F2", Store.Inv) + "|" + Pin;
        }
    }

    public interface IBillable
    {
        decimal CalculateTotal();
        string GetReceipt();
    }

    public class Appointment : IBillable
    {
        public int Id;
        public Patient Pet;
        public Veterinarian Vet;
        public Staff Groomer;
        public DateTime Start;
        public int Minutes;
        public ServiceType Service;
        public AppointmentStatus Status = AppointmentStatus.Scheduled;
        public string Diagnosis = "";
        public string Treatment = "";
        public bool Medication = false;
        public string SubServices = "";
        public string ProductsUsed = "";
        public decimal ProductsCharge = 0m;
        public string PaymentMethod = "";
        public decimal AmountPaid = 0m;
        public decimal DepositPaid = 0m;
        public string DepositMethod = "";

        public Appointment(int id, Patient pet, Veterinarian vet, DateTime start, int minutes, ServiceType service)
        {
            Id = id; Pet = pet; Vet = vet; Start = start; Minutes = minutes; Service = service;
        }

        public DateTime GetEnd() { return Start.AddMinutes(Minutes); }

        public bool IsWith(Veterinarian v, Staff g)
        {
            if (v != null && Vet != null && Vet.Id == v.Id) { return true; }
            if (g != null && Groomer != null && Groomer.Id == g.Id) { return true; }
            return false;
        }

        public string StatusText()
        {
            if (Status == AppointmentStatus.Treated) { return "To pay"; }
            return Status.ToString();
        }

        public string ProviderName()
        {
            if (Vet != null) { return "Dr. " + Vet.Name; }
            if (Groomer != null) { return Groomer.Name + " (Groomer)"; }
            return "-";
        }

        public int VetId() { if (Vet == null) { return 0; } return Vet.Id; }
        public int GroomerId() { if (Groomer == null) { return 0; } return Groomer.Id; }

        public bool Overlaps(DateTime otherStart, int otherMinutes)
        {
            return otherStart < GetEnd() && Start < otherStart.AddMinutes(otherMinutes);
        }

        public static decimal GetServiceFee(ServiceType service)
        {
            switch (service)
            {
                case ServiceType.Consultation: return 500m;
                case ServiceType.Checkup: return 350m;
                case ServiceType.Vaccination: return 400m;
                case ServiceType.Surgery: return 3000m;
                case ServiceType.Grooming: return 450m;
                default: return 0m;
            }
        }

        public static decimal GetGroomingFee(string option)
        {
            switch (option)
            {
                case "Nails": return 100m;
                case "Haircut": return 200m;
                case "Bathing": return 150m;
                default: return 0m;
            }
        }

        public static decimal GetSurgeryFee(string type)
        {
            switch (type)
            {
                case "Neuter": return 2500m;
                case "Spay": return 3500m;
                default: return 3000m;
            }
        }

        public decimal GetServiceTotal()
        {
            if (SubServices == "") { return GetServiceFee(Service); }
            if (Service == ServiceType.Surgery) { return GetSurgeryFee(SubServices); }
            if (Service != ServiceType.Grooming) { return GetServiceFee(Service); }
            decimal total = 0m;
            foreach (string option in SubServices.Split(';')) { total = total + GetGroomingFee(option); }
            return total;
        }

        public string ServiceName()
        {
            if (SubServices != "") { return Service + " (" + SubServices.Replace(";", ", ") + ")"; }
            return Service.ToString();
        }

        public decimal CalculateTotal()
        {
            decimal total = GetServiceTotal();
            if (Medication) { total = total + Pet.GetMedicationCharge(); }
            total = total + ProductsCharge;
            return total;
        }

        public decimal GetBalance() { return CalculateTotal() - DepositPaid; }

        public decimal GetDeposit()
        {
            if (Service != ServiceType.Surgery) { return 0m; }
            return Math.Round(GetServiceTotal() / 2m);
        }

        private static string Money(string label, decimal amount)
        {
            return label.PadRight(30) + ("PHP " + amount.ToString("N2")).PadLeft(14);
        }

        public string GetReceipt()
        {
            string bar = new string('=', 44);
            string dash = new string('-', 44);
            List<string> r = new List<string>();
            r.Add(bar);
            r.Add("          VETERINARY CLINIC - RECEIPT");
            r.Add(bar);
            r.Add("Receipt No   : " + Id);
            r.Add("Date         : " + Store.DateAndTime(Start));
            r.Add("Owner        : " + Pet.Owner);
            r.Add("Pet          : " + Pet.Name + " (" + Pet.GetSpecies() + ")");
            if (Vet != null) { r.Add("Veterinarian : Dr. " + Vet.Name + " (License: " + Vet.License + ")"); }
            else if (Groomer != null) { r.Add("Groomer      : " + Groomer.Name); }
            r.Add(dash);
            if (Service == ServiceType.Grooming && SubServices != "")
            {
                foreach (string option in SubServices.Split(';')) { r.Add(Money("Grooming - " + option, GetGroomingFee(option))); }
            }
            else if (Service == ServiceType.Surgery && SubServices != "") { r.Add(Money("Surgery - " + SubServices, GetSurgeryFee(SubServices))); }
            else { r.Add(Money(Service + " fee", GetServiceFee(Service))); }
            if (Medication) { r.Add(Money("Medication", Pet.GetMedicationCharge())); }
            if (ProductsCharge > 0m)
            {
                r.Add("Products used: " + ProductsUsed);
                r.Add(Money("Products", ProductsCharge));
            }
            r.Add(dash);
            r.Add(Money("TOTAL", CalculateTotal()));
            if (DepositPaid > 0m)
            {
                r.Add(Money("Less: deposit (" + DepositMethod + ")", -DepositPaid));
                r.Add(Money("BALANCE", GetBalance()));
            }
            if (PaymentMethod != "")
            {
                r.Add(Money("Paid (" + PaymentMethod + ")", AmountPaid));
                r.Add(Money("Change", AmountPaid - GetBalance()));
                r.Add("                *** PAID ***");
            }
            r.Add(bar);
            r.Add("        Thank you for trusting us!");
            return string.Join(Environment.NewLine, r);
        }

        public override string ToString()
        {
            return "[#" + Id + "] " + Store.DateAndTime(Start) + " - " + Store.Time(GetEnd()) + " | "
                   + Pet.Name + " (" + Pet.GetSpecies() + ") | " + ProviderName() + " | " + ServiceName() + " | " + StatusText();
        }

        public string ToLine()
        {
            return Id + "|" + Pet.Id + "|" + VetId() + "|" + Start.ToString("yyyy-MM-dd HH:mm", Store.Inv) + "|"
                   + Minutes + "|" + (int)Service + "|" + Status + "|" + Diagnosis + "|" + Treatment + "|" + Medication + "|" + SubServices
                   + "|" + ProductsUsed + "|" + ProductsCharge.ToString("F2", Store.Inv)
                   + "|" + PaymentMethod + "|" + AmountPaid.ToString("F2", Store.Inv)
                   + "|" + DepositMethod + "|" + DepositPaid.ToString("F2", Store.Inv)
                   + "|" + GroomerId();
        }
    }

    public static class Store
    {
        public static string Dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "VetClinicData");
        public static CultureInfo Inv = CultureInfo.InvariantCulture;

        public static string Time(DateTime d) { return d.ToString("hh:mm tt", Inv); }
        public static string DateAndTime(DateTime d) { return d.ToString("yyyy-MM-dd", Inv) + " " + Time(d); }

        public static bool Exists(string file) { return File.Exists(Path.Combine(Dir, file)); }

        public static List<string> Read(string file)
        {
            List<string> lines = new List<string>();
            try
            {
                string path = Path.Combine(Dir, file);
                if (File.Exists(path))
                {
                    foreach (string line in File.ReadAllLines(path))
                    {
                        if (line.Trim() != "") { lines.Add(line); }
                    }
                }
            }
            catch (Exception ex) { Console.WriteLine("  Could not read " + file + ": " + ex.Message); }
            return lines;
        }

        public static void Write(string file, List<string> lines)
        {
            try
            {
                string path = Path.Combine(Dir, file);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllLines(path, lines.ToArray());
            }
            catch (Exception ex) { Console.WriteLine("  Could not save " + file + ": " + ex.Message); }
        }
    }

    public class Clinic
    {
        public List<Patient> Patients = new List<Patient>();
        public List<Veterinarian> Vets = new List<Veterinarian>();
        public List<Staff> Staffs = new List<Staff>();
        public List<Appointment> Appointments = new List<Appointment>();

        public int NextPatientId()
        {
            int max = 0;
            foreach (Patient p in Patients) { if (p.Id > max) { max = p.Id; } }
            return max + 1;
        }

        public int NextAppointmentId()
        {
            int max = 0;
            foreach (Appointment a in Appointments) { if (a.Id > max) { max = a.Id; } }
            return max + 1;
        }

        public int NextStaffId()
        {
            int max = 0;
            foreach (Staff st in Staffs) { if (st.Id > max) { max = st.Id; } }
            return max + 1;
        }

        public Staff FindStaff(int id)
        {
            foreach (Staff st in Staffs) { if (st.Id == id) { return st; } }
            return null;
        }

        public Patient FindPatient(int id)
        {
            foreach (Patient p in Patients) { if (p.Id == id) { return p; } }
            return null;
        }

        public Veterinarian FindVet(int id)
        {
            foreach (Veterinarian v in Vets) { if (v.Id == id) { return v; } }
            return null;
        }

        public Appointment FindAppointment(int id)
        {
            foreach (Appointment a in Appointments) { if (a.Id == id) { return a; } }
            return null;
        }

        public string CheckConflict(Veterinarian vet, Staff groomer, Patient pet, DateTime start, int minutes)
        {
            foreach (Appointment a in Appointments)
            {
                if (a.Status != AppointmentStatus.Scheduled || !a.Overlaps(start, minutes)) { continue; }
                string time = Store.Time(a.Start) + " - " + Store.Time(a.GetEnd()) + " (appointment #" + a.Id + ").";
                if (a.IsWith(vet, groomer))
                {
                    if (vet != null) { return "Dr. " + vet.Name + " is already booked " + time; }
                    return groomer.Name + " is already booked " + time;
                }
                if (a.Pet.Id == pet.Id) { return pet.Name + " already has an appointment " + time; }
            }
            return null;
        }

        public Appointment Book(Patient pet, Veterinarian vet, Staff groomer, DateTime start, int minutes, ServiceType service, out string error)
        {
            error = CheckConflict(vet, groomer, pet, start, minutes);
            if (error != null) { return null; }
            Appointment appt = new Appointment(NextAppointmentId(), pet, vet, start, minutes, service);
            appt.Groomer = groomer;
            Appointments.Add(appt);
            return appt;
        }

        public List<Patient> SearchPatients(string term)
        {
            List<Patient> result = new List<Patient>();
            int id;
            bool isNumber = int.TryParse(term, out id);
            foreach (Patient p in Patients)
            {
                if (term.ToLower() == "all") { result.Add(p); }
                else if (isNumber && p.Id == id) { result.Add(p); }
                else if (!isNumber)
                {
                    if (p.Name.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0
                        || p.Owner.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0
                        || p.Contact.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0
                        || p.GetSpecies().IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        result.Add(p);
                    }
                }
            }
            return result;
        }

        public void Save()
        {
            List<string> lines = new List<string>();
            foreach (Veterinarian v in Vets)
            {
                lines.Add(v.Id + "|" + v.Name + "|" + v.Specialty + "|" + v.Pin + "|" + v.SurgerySkill + "|" + v.License + "|" + v.Contact + "|" + v.Salary.ToString("F2", Store.Inv));
            }
            Store.Write("vets.txt", lines);

            lines = new List<string>();
            foreach (Staff st in Staffs) { lines.Add(st.ToLine()); }
            Store.Write("staff.txt", lines);

            lines = new List<string>();
            foreach (Patient p in Patients) { lines.Add(p.ToLine()); }
            Store.Write("patients.txt", lines);

            lines = new List<string>();
            foreach (Appointment a in Appointments) { lines.Add(a.ToLine()); }
            Store.Write("appointments.txt", lines);
        }

        private static Patient PatientFromLine(string line)
        {
            string[] f = line.Split('|');
            int id = int.Parse(f[1]);
            int age = int.Parse(f[3]);
            Patient p;
            if (f[0] == "Dog") { p = new Dog(id, f[2], age, f[4], f[5], f[7], double.Parse(f[8], Store.Inv)); }
            else if (f[0] == "Cat") { p = new Cat(id, f[2], age, f[4], f[5], bool.Parse(f[7])); }
            else if (f[0] == "Exotic") { p = new ExoticPet(id, f[2], age, f[4], f[5], f[7]); }
            else { throw new Exception("unknown pet type"); }
            if (f[6] != "") { p.Vaccinations.AddRange(f[6].Split(';')); }
            return p;
        }

        public bool Load()
        {
            List<string> vetLines = Store.Read("vets.txt");
            if (vetLines.Count == 0) { return false; }
            Vets.Clear(); Staffs.Clear(); Patients.Clear(); Appointments.Clear();

            foreach (string line in vetLines)
            {
                try
                {
                    string[] f = line.Split('|');
                    string pin = "1234";
                    if (f.Length > 3) { pin = f[3]; }
                    string skill = "None";
                    if (f.Length > 4) { skill = f[4]; }
                    if (skill != "Neuter" && skill != "Spay" && skill != "Both") { skill = "None"; }
                    string license = "";
                    if (f.Length > 5) { license = f[5]; }
                    string contact = "";
                    if (f.Length > 6) { contact = f[6]; }
                    decimal salary = 0m;
                    if (f.Length > 7) { salary = decimal.Parse(f[7], Store.Inv); }
                    Vets.Add(new Veterinarian(int.Parse(f[0]), f[1], f[2], pin, skill, license, contact, salary));
                }
                catch (Exception) { Console.WriteLine("  Skipped bad line in vets.txt: " + line); }
            }

            foreach (string line in Store.Read("staff.txt"))
            {
                try
                {
                    string[] f = line.Split('|');
                    string pin = "1234";
                    if (f.Length > 6) { pin = f[6]; }
                    Staffs.Add(new Staff(int.Parse(f[0]), f[1], f[2], f[3], f[4], decimal.Parse(f[5], Store.Inv), pin));
                }
                catch (Exception) { Console.WriteLine("  Skipped bad line in staff.txt: " + line); }
            }

            foreach (string line in Store.Read("patients.txt"))
            {
                try { Patients.Add(PatientFromLine(line)); }
                catch (Exception) { Console.WriteLine("  Skipped bad line in patients.txt: " + line); }
            }

            foreach (string line in Store.Read("appointments.txt"))
            {
                try
                {
                    string[] f = line.Split('|');
                    Patient pet = FindPatient(int.Parse(f[1]));
                    Veterinarian vet = FindVet(int.Parse(f[2]));
                    Staff groomer = null;
                    if (f.Length > 17) { groomer = FindStaff(int.Parse(f[17])); }
                    if (pet == null || (vet == null && groomer == null)) { throw new Exception("missing pet, vet or groomer"); }
                    Appointment a = new Appointment(int.Parse(f[0]), pet, vet,
                        DateTime.ParseExact(f[3], "yyyy-MM-dd HH:mm", Store.Inv), int.Parse(f[4]), (ServiceType)int.Parse(f[5]));
                    a.Groomer = groomer;
                    a.Status = (AppointmentStatus)Enum.Parse(typeof(AppointmentStatus), f[6]);
                    a.Diagnosis = f[7];
                    a.Treatment = f[8];
                    a.Medication = bool.Parse(f[9]);
                    if (f.Length > 10) { a.SubServices = f[10]; }
                    if (f.Length > 12)
                    {
                        a.ProductsUsed = f[11];
                        a.ProductsCharge = decimal.Parse(f[12], Store.Inv);
                    }
                    if (f.Length > 14)
                    {
                        a.PaymentMethod = f[13];
                        a.AmountPaid = decimal.Parse(f[14], Store.Inv);
                    }
                    if (f.Length > 16)
                    {
                        a.DepositMethod = f[15];
                        a.DepositPaid = decimal.Parse(f[16], Store.Inv);
                    }
                    Appointments.Add(a);
                }
                catch (Exception) { Console.WriteLine("  Skipped bad line in appointments.txt: " + line); }
            }
            return true;
        }

        public void SeedStaff()
        {
            Staffs.Clear();
            Staffs.Add(new Staff(1, "Maria Santos", "Receptionist", "0918-200-0001", "Mon-Sat 8AM-4PM", 18000m, "5555"));
            Staffs.Add(new Staff(2, "John Dela Cruz", "Veterinary Assistant", "0918-200-0002", "Mon-Fri 9AM-5PM", 20000m, "0000"));
            Staffs.Add(new Staff(3, "Ana Villanueva", "Groomer", "0918-200-0003", "Tue-Sat 9AM-5PM", 17000m, "0000"));
            Staffs.Add(new Staff(4, "Mark Tan", "Veterinary Assistant", "0918-200-0004", "Mon-Sat 8AM-4PM", 20000m, "0000"));
        }

        public void Seed()
        {
            Vets.Add(new Veterinarian(1, "Reyes", "General Practice", "1111", "Both", "PRC-0012345", "0917-100-0001", 38000m));
            Vets.Add(new Veterinarian(2, "Santos", "Surgery", "2222", "Both", "PRC-0012346", "0917-100-0002", 42000m));
            Vets.Add(new Veterinarian(3, "Cruz", "Exotic Animals", "3333", "Both", "PRC-0012347", "0917-100-0003", 40000m));
            Vets.Add(new Veterinarian(4, "Garcia", "Surgery", "4444", "Both", "PRC-0012348", "0917-100-0004", 42000m));
            SeedStaff();

            Patients.Add(new Dog(NextPatientId(), "Bantay", 4, "Maria Lopez", "0917-111-2222", "Aspin", 14.5));
            Patients[0].AddVaccine("Rabies", DateTime.Today.AddDays(-400));
            Patients.Add(new Cat(NextPatientId(), "Mingming", 2, "Carlo Tan", "0918-333-4444", true));
            Patients.Add(new ExoticPet(NextPatientId(), "Thumper", 1, "Ana Go", "0919-555-6666", "Rabbit"));

            string error;
            DateTime tomorrow = DateTime.Today.AddDays(1);
            Book(Patients[0], Vets[0], null, tomorrow.AddHours(9), 30, ServiceType.Checkup, out error);
            Book(Patients[2], Vets[2], null, tomorrow.AddHours(10), 45, ServiceType.Consultation, out error);
        }
    }

    public class Product
    {
        public int Id;
        public string Name;
        public string Category;
        public decimal Cost;
        public decimal Price;
        public int Stock;
        public int Reorder;
        public string Supplier;

        public Product(int id, string name, string category, decimal cost, decimal price, int stock, int reorder, string supplier)
        {
            Id = id; Name = name; Category = category; Cost = cost; Price = price; Stock = stock; Reorder = reorder; Supplier = supplier;
        }

        public string Status()
        {
            if (Stock == 0) { return "OUT"; }
            if (Stock <= Reorder) { return "LOW"; }
            return "OK";
        }

        public bool ForCounter() { return Category == "Pet Food" || Category == "Grooming" || Category == "Accessories"; }

        public string ToLine()
        {
            return Id + "|" + Name + "|" + Category + "|" + Cost.ToString("F2", Store.Inv) + "|" + Price.ToString("F2", Store.Inv)
                   + "|" + Stock + "|" + Reorder + "|" + Supplier;
        }
    }

    public class Purchase
    {
        public DateTime Date;
        public string ProductName;
        public int Qty;
        public decimal UnitCost;
        public string Supplier;

        public Purchase(DateTime date, string productName, int qty, decimal unitCost, string supplier)
        { Date = date; ProductName = productName; Qty = qty; UnitCost = unitCost; Supplier = supplier; }

        public decimal Total() { return Qty * UnitCost; }
    }

    public class Equipment
    {
        public int Id;
        public string Name;
        public string Category;
        public int Qty;
        public decimal UnitCost;
        public DateTime DateBought;
        public string Condition;
        public string Location;

        public Equipment(int id, string name, string category, int qty, decimal unitCost, DateTime dateBought, string condition, string location)
        {
            Id = id; Name = name; Category = category; Qty = qty; UnitCost = unitCost; DateBought = dateBought; Condition = condition; Location = location;
        }

        public decimal TotalValue() { return Qty * UnitCost; }

        public string ToLine()
        {
            return Id + "|" + Name + "|" + Category + "|" + Qty + "|" + UnitCost.ToString("F2", Store.Inv)
                   + "|" + DateBought.ToString("yyyy-MM-dd", Store.Inv) + "|" + Condition + "|" + Location;
        }
    }

    public class Sale
    {
        public DateTime Date;
        public string Description;
        public decimal Amount;
        public Sale(DateTime date, string description, decimal amount) { Date = date; Description = description; Amount = amount; }
    }

    internal static class Program
    {
        private static Clinic clinic = new Clinic();
        private const string AdminPassword = "admin123";
        private const string ExoticSpecialty = "Exotic Animals";
        private const int OpenHour = 9;
        private const int CloseHour = 17;

        private static void Main()
        {
            if (clinic.Load()) { Console.WriteLine("  Saved data loaded from: " + Store.Dir); }
            else
            {
                clinic.Seed();
                clinic.Save();
                Console.WriteLine("  No saved data found. Sample data created in: " + Store.Dir);
            }
            if (!Store.Exists("staff.txt")) { clinic.SeedStaff(); clinic.Save(); }
            if (!Store.Exists("products.txt")) { SeedProducts(); }
            if (!Store.Exists("purchases.txt")) { SeedPurchases(); }
            if (!Store.Exists("equipment.txt")) { SeedEquipment(); }
            if (!Store.Exists("sales.txt")) { SeedSales(); }
            SeedCatalogs();
            Pause();

            while (true)
            {
                Header("VETERINARY CLINIC SYSTEM - WHO IS USING?");
                Console.WriteLine("  1. Admin (business owner)");
                Console.WriteLine("  2. Doctor");
                Console.WriteLine("  3. Customer");
                Console.WriteLine("  4. Receptionist");
                Console.WriteLine("  0. Exit");

                int choice = ReadInt("\nChoose: ", 0, 4);
                if (choice == 1) { AdminMenu(); }
                else if (choice == 2) { DoctorMenu(); }
                else if (choice == 3) { CustomerMenu(); }
                else if (choice == 4) { ReceptionistMenu(); }
                if (choice != 0) { currentUser = ""; }
                else
                {
                    clinic.Save();
                    Console.WriteLine("\nGoodbye!");
                    return;
                }
            }
        }

        private static void AdminMenu()
        {
            Header("ADMIN LOGIN");
            if (!CheckPassword(AdminPassword, "Admin password: ", "Admin")) { return; }

            while (true)
            {
                Header("ADMIN");
                Console.WriteLine("  Business money: PHP " + BusinessMoney().ToString("N2") + "\n");
                ShowLowStock(LoadProducts());
                ShowEquipmentAlerts(LoadEquipment());
                Console.WriteLine("  1. Staff (doctors and other staff, salaries)");
                Console.WriteLine("  2. Products and stock (buy stock)");
                Console.WriteLine("  3. Equipment (buy, repair, condition)");
                Console.WriteLine("  4. Sales reports");
                Console.WriteLine("  5. Profit report (sales minus purchases, repairs and salaries)");
                Console.WriteLine("  6. Data import / export (txt files)");
                Console.WriteLine("  7. Activity log (who did what)");
                Console.WriteLine("  0. Logout");

                int choice = ReadInt("\nChoose: ", 0, 7);
                if (choice == 1) { StaffMenu(); }
                else if (choice == 2) { InventoryMenu(true); }
                else if (choice == 3) { EquipmentMenu(true); }
                else if (choice == 4) { SalesMenu(); }
                else if (choice == 5) { ProfitReport(ReadInt("Year (2023-2026): ", 2023, 2026)); }
                else if (choice == 6) { ImportExportMenu(); }
                else if (choice == 7) { ShowLog(); }
                else { return; }
            }
        }

        private static void StaffMenu()
        {
            while (true)
            {
                Header("STAFF");
                ShowStaff();
                Console.WriteLine("\n  1. Add a staff member");
                Console.WriteLine("  2. Edit a staff member (role, contact, shift, salary)");
                Console.WriteLine("  3. Remove a staff member");
                Console.WriteLine("  4. Edit a doctor (license, contact, salary, surgeries)");
                Console.WriteLine("  5. Payroll report");
                Console.WriteLine("  0. Back");

                int choice = ReadInt("\nChoose: ", 0, 5);
                if (choice == 0) { return; }
                if (choice == 1) { AddStaff(); }
                else if (choice == 2) { EditStaff(); }
                else if (choice == 3) { RemoveStaff(); }
                else if (choice == 4) { EditDoctor(); }
                else { ShowPayroll(); }
            }
        }

        private static void ShowStaff()
        {
            List<string[]> rows = new List<string[]>();
            foreach (Veterinarian v in clinic.Vets)
            {
                rows.Add(new string[] { "D" + v.Id, "Dr. " + v.Name, "Veterinarian", v.License, v.Contact, "By appointment", v.Salary.ToString("N2") });
            }
            foreach (Staff st in clinic.Staffs)
            {
                rows.Add(new string[] { "S" + st.Id, st.Name, st.Role, "-", st.Contact, st.Shift, st.Salary.ToString("N2") });
            }
            PrintTable(new string[] { "ID", "Name", "Role", "License", "Contact", "Shift", "Salary/month" }, rows, new int[] { 6 });
        }

        private static void AddStaff()
        {
            Console.WriteLine("\n  Role: 1. Receptionist   2. Veterinary Assistant   3. Groomer");
            int role = ReadInt("Role (0 = go back): ", 0, 3);
            if (role == 0) { return; }
            string[] roles = { "", "Receptionist", "Veterinary Assistant", "Groomer" };
            string name = ReadString("Full name: ");
            string contact = ReadString("Contact number: ");
            string shift = ReadString("Shift (for example Mon-Sat 8AM-4PM): ");
            decimal salary = (decimal)ReadDouble("Monthly salary (PHP): ");
            string pin = ReadString("Login PIN (used by receptionists): ");
            clinic.Staffs.Add(new Staff(clinic.NextStaffId(), name, roles[role], contact, shift, salary, pin));
            clinic.Save();
            Log("Added staff " + name + " (" + roles[role] + ")");
            Console.WriteLine("  Staff member added.");
            Pause();
        }

        private static void EditStaff()
        {
            int id = ReadInt("\nStaff ID (the number after S, 0 = go back): ", 0, 9999);
            if (id == 0) { return; }
            Staff st = clinic.FindStaff(id);
            if (st == null)
            {
                Console.WriteLine("  Staff member not found.");
                Pause();
                return;
            }
            Console.WriteLine("  1. Role   2. Contact   3. Shift   4. Salary   5. PIN");
            int field = ReadInt("Change (0 = go back): ", 0, 5);
            if (field == 0) { return; }
            if (field == 1)
            {
                Console.WriteLine("  Role: 1. Receptionist   2. Veterinary Assistant   3. Groomer");
                string[] roles = { "", "Receptionist", "Veterinary Assistant", "Groomer" };
                st.Role = roles[ReadInt("New role: ", 1, 3)];
            }
            else if (field == 2) { st.Contact = ReadString("New contact number: "); }
            else if (field == 3) { st.Shift = ReadString("New shift: "); }
            else if (field == 4) { st.Salary = (decimal)ReadDouble("New monthly salary (PHP): "); }
            else { st.Pin = ReadString("New PIN: "); }
            clinic.Save();
            Log("Changed the details of staff " + st.Name + " (role " + st.Role + ", salary PHP " + st.Salary.ToString("N2") + ")");
            Console.WriteLine("  Saved.");
            Pause();
        }

        private static void RemoveStaff()
        {
            int id = ReadInt("\nStaff ID to remove (the number after S, 0 = go back): ", 0, 9999);
            if (id == 0) { return; }
            Staff st = clinic.FindStaff(id);
            if (st == null)
            {
                Console.WriteLine("  Staff member not found.");
                Pause();
                return;
            }
            foreach (Appointment a in clinic.Appointments)
            {
                if (a.Groomer != null && a.Groomer.Id == st.Id)
                {
                    Console.WriteLine("  " + st.Name + " has grooming appointments in the records, so this staff member cannot be removed.");
                    Pause();
                    return;
                }
            }
            if (ReadYesNo("  Remove " + st.Name + "? (y/n): "))
            {
                clinic.Staffs.Remove(st);
                clinic.Save();
                Log("Removed staff " + st.Name);
                Console.WriteLine("  Removed.");
            }
            Pause();
        }

        private static void EditDoctor()
        {
            int id = ReadInt("\nDoctor ID (the number after D, 0 = go back): ", 0, 9999);
            if (id == 0) { return; }
            Veterinarian v = clinic.FindVet(id);
            if (v == null)
            {
                Console.WriteLine("  Doctor not found.");
                Pause();
                return;
            }
            Console.WriteLine("  1. License number   2. Contact   3. Salary   4. Surgeries the doctor does");
            int field = ReadInt("Change (0 = go back): ", 0, 4);
            if (field == 0) { return; }
            if (field == 1) { v.License = ReadString("New license number: "); }
            else if (field == 2) { v.Contact = ReadString("New contact number: "); }
            else if (field == 3) { v.Salary = (decimal)ReadDouble("New monthly salary (PHP): "); }
            else
            {
                Console.WriteLine("  Surgeries: 1. Neuter only   2. Spay only   3. Both   4. None");
                string[] skills = { "", "Neuter", "Spay", "Both", "None" };
                v.SurgerySkill = skills[ReadInt("Surgeries the doctor does: ", 1, 4)];
            }
            clinic.Save();
            Log("Changed the details of Dr. " + v.Name + " (surgeries " + v.SurgerySkill + ", salary PHP " + v.Salary.ToString("N2") + ")");
            Console.WriteLine("  Saved.");
            Pause();
        }

        private static decimal MonthlyPayroll()
        {
            decimal total = 0m;
            foreach (Veterinarian v in clinic.Vets) { total = total + v.Salary; }
            foreach (Staff st in clinic.Staffs) { total = total + st.Salary; }
            return total;
        }

        private static void ShowPayroll()
        {
            Header("PAYROLL REPORT");
            List<string[]> rows = new List<string[]>();
            List<string> labels = new List<string>();
            List<double> values = new List<double>();
            foreach (Veterinarian v in clinic.Vets)
            {
                rows.Add(new string[] { "Dr. " + v.Name, "Veterinarian", v.Salary.ToString("N2"), (v.Salary * 12).ToString("N2") });
                labels.Add("Dr. " + v.Name);
                values.Add((double)v.Salary);
            }
            foreach (Staff st in clinic.Staffs)
            {
                rows.Add(new string[] { st.Name, st.Role, st.Salary.ToString("N2"), (st.Salary * 12).ToString("N2") });
                labels.Add(st.Name);
                values.Add((double)st.Salary);
            }
            decimal monthly = MonthlyPayroll();
            rows.Add(new string[] { "TOTAL", "", monthly.ToString("N2"), (monthly * 12).ToString("N2") });
            PrintTable(new string[] { "Name", "Role", "Monthly (PHP)", "Yearly (PHP)" }, rows, new int[] { 2, 3 });
            ShowBarChart("Monthly salary (PHP)", labels, values);
            Pause();
        }

        private static void ProfitReport(int year)
        {
            Header("PROFIT REPORT - " + year + " (sales minus purchases, repairs and salaries)");
            List<Sale> sales = LoadSales();
            List<Purchase> purchases = LoadPurchases();
            List<string[]> rows = new List<string[]>();
            List<string> labels = new List<string>();
            List<double> values = new List<double>();
            decimal totalSales = 0m;
            decimal totalSpent = 0m;
            decimal totalPayroll = 0m;
            decimal payroll = MonthlyPayroll();
            for (int month = 1; month <= 12; month++)
            {
                if (new DateTime(year, month, 1) > DateTime.Today) { continue; }
                decimal income = 0m;
                foreach (Sale sale in sales)
                {
                    if (sale.Date.Year == year && sale.Date.Month == month) { income = income + sale.Amount; }
                }
                decimal spent = 0m;
                foreach (Purchase pu in purchases)
                {
                    if (pu.Date.Year == year && pu.Date.Month == month) { spent = spent + pu.Total(); }
                }
                decimal profit = income - spent - payroll;
                string monthName = new DateTime(year, month, 1).ToString("MMMM", Store.Inv);
                rows.Add(new string[] { monthName, income.ToString("N2"), spent.ToString("N2"), payroll.ToString("N2"), profit.ToString("N2") });
                labels.Add(monthName);
                if (profit < 0m) { values.Add(0.0); } else { values.Add((double)profit); }
                totalSales = totalSales + income;
                totalSpent = totalSpent + spent;
                totalPayroll = totalPayroll + payroll;
            }
            rows.Add(new string[] { "TOTAL", totalSales.ToString("N2"), totalSpent.ToString("N2"), totalPayroll.ToString("N2"), (totalSales - totalSpent - totalPayroll).ToString("N2") });
            PrintTable(new string[] { "Month", "Sales (PHP)", "Purchases (PHP)", "Salaries (PHP)", "Profit (PHP)" }, rows, new int[] { 1, 2, 3, 4 });
            Console.WriteLine("\n  Salaries use the current monthly payroll (see Staff > Payroll report).");
            ShowBarChart("Profit per month (PHP)", labels, values);
            Pause();
        }

        private static string[] dataFiles = { "vets.txt", "staff.txt", "patients.txt", "appointments.txt", "products.txt", "purchases.txt", "sales.txt", "equipment.txt" };

        private static void ImportExportMenu()
        {
            while (true)
            {
                Header("DATA IMPORT / EXPORT (txt files)");
                Console.WriteLine("  1. Export all data to a folder");
                Console.WriteLine("  2. Import all data from a folder");
                Console.WriteLine("  0. Back");

                int choice = ReadInt("\nChoose: ", 0, 2);
                if (choice == 0) { return; }

                string defaultFolder = Path.Combine(Store.Dir, "export");
                Console.WriteLine("\n  Press Enter to use: " + defaultFolder);
                string folder = Input("Folder path: ").Trim('"');
                if (folder == "") { folder = defaultFolder; }

                if (choice == 2 && !ReadYesNo("  Import replaces your current data with the files in that folder. Continue? (y/n): "))
                {
                    continue;
                }

                try
                {
                    int count = 0;
                    if (choice == 1)
                    {
                        clinic.Save();
                        Directory.CreateDirectory(folder);
                        foreach (string file in dataFiles)
                        {
                            if (Store.Exists(file))
                            {
                                File.Copy(Path.Combine(Store.Dir, file), Path.Combine(folder, file), true);
                                count++;
                            }
                        }
                        Log("Exported " + count + " data file(s) to " + folder);
                        Console.WriteLine("  Exported " + count + " file(s) to: " + folder);
                    }
                    else if (!Directory.Exists(folder)) { Console.WriteLine("  Folder not found."); }
                    else
                    {
                        foreach (string file in dataFiles)
                        {
                            string source = Path.Combine(folder, file);
                            if (File.Exists(source))
                            {
                                File.Copy(source, Path.Combine(Store.Dir, file), true);
                                count++;
                            }
                        }
                        if (!clinic.Load()) { Console.WriteLine("  No vets found, so clinic data was not reloaded."); }
                        Log("Imported " + count + " data file(s) from " + folder);
                        Console.WriteLine("  Imported " + count + " file(s) from: " + folder);
                    }
                }
                catch (Exception ex) { Console.WriteLine("  Failed: " + ex.Message); }
                Pause();
            }
        }

        private static void DoctorMenu()
        {
            Header("DOCTOR LOGIN");
            ShowVets("", "");
            int doctorNumber = ReadInt("\nYour doctor ID (0 = go back): ", 0, 9999);
            if (doctorNumber == 0) { return; }
            Veterinarian me = clinic.FindVet(doctorNumber);
            if (me == null)
            {
                Console.WriteLine("  Doctor not found.");
                Pause();
                return;
            }
            if (!CheckPassword(me.Pin, "PIN for Dr. " + me.Name + ": ", "Dr. " + me.Name)) { return; }

            while (true)
            {
                Header("DOCTOR - Dr. " + me.Name + " (License: " + me.License + ")");
                Console.WriteLine("  1. Products and stock (view)");
                Console.WriteLine("  2. My scheduled appointments");
                Console.WriteLine("  3. Finish an appointment (the customer pays at the front desk)");
                Console.WriteLine("  4. Patient history lookup");
                Console.WriteLine("  5. Clinic equipment (view)");
                Console.WriteLine("  0. Logout");

                int choice = ReadInt("\nChoose: ", 0, 5);
                if (choice == 1) { InventoryMenu(false); }
                else if (choice == 2) { ListScheduled(me); Pause(); }
                else if (choice == 3) { CompleteAppointment(me); }
                else if (choice == 4) { HistoryLookup(); }
                else if (choice == 5) { EquipmentMenu(false); }
                else { return; }
            }
        }

        private static int ListScheduled(Veterinarian me)
        {
            Header("SCHEDULED APPOINTMENTS - Dr. " + me.Name + " (License: " + me.License + ")");
            List<Appointment> mine = new List<Appointment>();
            foreach (Appointment a in clinic.Appointments)
            {
                if (a.Vet != null && a.Vet.Id == me.Id && a.Status == AppointmentStatus.Scheduled) { mine.Add(a); }
            }
            ShowAppointments(mine);
            return mine.Count;
        }

        private static void CompleteAppointment(Veterinarian me)
        {
            if (ListScheduled(me) == 0)
            {
                Pause();
                return;
            }
            int number = ReadInt("\nAppointment ID to complete (0 = go back): ", 0, 9999);
            if (number == 0) { return; }
            Appointment a = clinic.FindAppointment(number);
            if (a == null || a.Vet == null || a.Vet.Id != me.Id || a.Status != AppointmentStatus.Scheduled)
            {
                Console.WriteLine("  You have no scheduled appointment with that ID.");
                Pause();
                return;
            }

            Console.WriteLine("\n  Species check: " + a.Pet.GetSpeciesCheck());
            a.Diagnosis = ReadString("Diagnosis / notes: ");
            a.Treatment = ReadString("Treatment given: ");
            bool vaccineGiven = AddProductsUsed(a);
            if (a.Service == ServiceType.Vaccination && !vaccineGiven) { a.Pet.AddVaccine(ReadString("Vaccine given: "), DateTime.Today); }
            if (a.Service != ServiceType.Grooming && a.ProductsUsed == "") { a.Medication = ReadYesNo("Medication prescribed? (y/n): "); }

            a.Status = AppointmentStatus.Treated;
            clinic.Save();
            Log("Finished the treatment of " + a.Pet.Name + " (appointment #" + a.Id + "), bill PHP " + a.CalculateTotal().ToString("N2"));
            Console.WriteLine("\n  Treatment saved. Total bill: PHP " + a.CalculateTotal().ToString("N2") + " (balance to pay: PHP " + a.GetBalance().ToString("N2") + ").");
            Console.WriteLine("  Please send the customer to the front desk. The receptionist takes the payment and prints the receipt.");
            Pause();
        }

        private static void FinishAppointment(Appointment a)
        {
            decimal paid;
            if (a.DepositPaid > 0m)
            {
                Console.WriteLine("\n  Total bill: PHP " + a.CalculateTotal().ToString("N2") + "   Deposit already paid: PHP " + a.DepositPaid.ToString("N2"));
            }
            a.PaymentMethod = TakePayment(a.GetBalance(), out paid);
            a.AmountPaid = paid;
            a.Status = AppointmentStatus.Completed;
            clinic.Save();
            RecordSale(a);
            Log("Payment of PHP " + a.CalculateTotal().ToString("N2") + " received (" + a.PaymentMethod + ") for appointment #" + a.Id);

            List<string> receipt = new List<string>();
            receipt.Add(a.GetReceipt());
            Store.Write("receipts/receipt_" + a.Id + ".txt", receipt);

            Console.WriteLine("\n" + a.GetReceipt());
            Console.WriteLine("\n  Receipt saved in: " + Path.Combine(Store.Dir, "receipts"));
            Pause();
        }

        private static void VaccinationReminders()
        {
            Header("VACCINATION REMINDERS");
            Console.WriteLine("  Dogs and cats need a booster every year. Owners to call:");
            List<string[]> rows = new List<string[]>();
            for (int pass = 1; pass <= 3; pass++)
            {
                foreach (Patient p in clinic.Patients)
                {
                    string status = p.VaccineStatus(DateTime.Today);
                    bool show = false;
                    if (pass == 1 && status.StartsWith("OVERDUE")) { show = true; }
                    else if (pass == 2 && status.StartsWith("Due")) { show = true; }
                    else if (pass == 3 && (status.StartsWith("Never") || status.StartsWith("No dated"))) { show = true; }
                    if (!show) { continue; }

                    string last = "-";
                    if (p.LastVaccineDate() != DateTime.MinValue) { last = p.LastVaccineDate().ToString("yyyy-MM-dd"); }
                    rows.Add(new string[] { p.Id.ToString(), p.Name, p.Owner, p.Contact, last, status });
                }
            }
            PrintTable(new string[] { "ID", "Pet", "Owner", "Contact", "Last vaccine", "Booster" }, rows, new int[] { 0 });
            Pause();
        }

        private static void DaySchedule()
        {
            Header("SCHEDULE OF A DAY");
            string text = Input("Date (yyyy-MM-dd, press Enter for today): ");
            DateTime day = DateTime.Today;
            if (text != "" && !DateTime.TryParseExact(text, "yyyy-MM-dd", Store.Inv, DateTimeStyles.None, out day))
            {
                Console.WriteLine("  Please use the format yyyy-MM-dd, for example 2026-12-05.");
                Pause();
                return;
            }

            List<Appointment> list = new List<Appointment>();
            foreach (Appointment a in clinic.Appointments)
            {
                if (a.Start.Date == day.Date && a.Status != AppointmentStatus.Cancelled) { list.Add(a); }
            }
            for (int i = 1; i < list.Count; i++)
            {
                Appointment current = list[i];
                int j = i - 1;
                while (j >= 0 && list[j].Start > current.Start)
                {
                    list[j + 1] = list[j];
                    j--;
                }
                list[j + 1] = current;
            }

            Header("SCHEDULE - " + day.ToString("dddd, MMMM d, yyyy", Store.Inv));
            ShowAppointments(list);
            int toPay = 0;
            foreach (Appointment a in list) { if (a.Status == AppointmentStatus.Treated) { toPay++; } }
            Console.WriteLine("\n  " + list.Count + " appointment(s) on this day. Waiting for payment: " + toPay + ".");
            Pause();
        }

        private static void CollectPayment()
        {
            Header("COLLECT PAYMENT");
            List<Appointment> list = new List<Appointment>();
            foreach (Appointment a in clinic.Appointments)
            {
                if (a.Status == AppointmentStatus.Treated) { list.Add(a); }
                else if (a.Service == ServiceType.Grooming && a.Status == AppointmentStatus.Scheduled) { list.Add(a); }
            }
            Console.WriteLine("  Finished visits waiting for payment, and groomings:");
            ShowAppointments(list);
            if (list.Count == 0)
            {
                Pause();
                return;
            }

            int number = ReadInt("\nAppointment ID to collect payment for (0 = go back): ", 0, 9999);
            if (number == 0) { return; }
            Appointment chosen = clinic.FindAppointment(number);
            if (chosen == null || !list.Contains(chosen))
            {
                Console.WriteLine("  That appointment is not in the list.");
                Pause();
                return;
            }
            if (chosen.Status == AppointmentStatus.Scheduled)
            {
                chosen.Diagnosis = "Grooming";
                chosen.Treatment = chosen.ServiceName();
                AddProductsUsed(chosen);
            }
            FinishAppointment(chosen);
        }

        private static bool TakeDeposit(Appointment a)
        {
            decimal deposit = a.GetDeposit();
            Console.WriteLine("\n  COST ESTIMATE - " + a.ServiceName() + " for " + a.Pet.Name);
            Console.WriteLine("  Surgery fee                    : PHP " + a.GetServiceTotal().ToString("N2"));
            Console.WriteLine("  Deposit needed now (50%)       : PHP " + deposit.ToString("N2"));
            Console.WriteLine("  Balance paid after the surgery : PHP " + (a.GetServiceTotal() - deposit).ToString("N2") + " (plus any medicine or products used)");
            if (!ReadYesNo("\n  Pay the deposit now to confirm the booking? (y/n): ")) { return false; }

            decimal paid;
            a.DepositMethod = TakePayment(deposit, out paid);
            a.DepositPaid = deposit;
            if (paid > deposit) { Console.WriteLine("  Change: PHP " + (paid - deposit).ToString("N2")); }
            Log("Deposit of PHP " + deposit.ToString("N2") + " received (" + a.DepositMethod + ") for appointment #" + a.Id);
            Console.WriteLine("  Deposit of PHP " + deposit.ToString("N2") + " received (" + a.DepositMethod + ").");
            return true;
        }

        private static string TakePayment(decimal total, out decimal paid)
        {
            paid = 0m;
            Console.WriteLine("\n  Amount due: PHP " + total.ToString("N2"));
            Console.WriteLine("  Payment method: 1. Cash   2. GCash   3. Card");
            int choice = ReadInt("Payment method: ", 1, 3);
            if (choice == 1)
            {
                while (true)
                {
                    paid = (decimal)ReadDouble("Cash received (PHP): ");
                    if (paid >= total) { break; }
                    Console.WriteLine("  Not enough. The amount due is PHP " + total.ToString("N2") + ".");
                }
                return "Cash";
            }
            paid = total;
            if (choice == 2) { return "GCash"; }
            return "Card";
        }

        private static bool AddProductsUsed(Appointment a)
        {
            bool vaccine = false;
            while (true)
            {
                List<Product> products = LoadProducts();
                List<Product> available = new List<Product>();
                foreach (Product p in products) { if (p.Stock > 0) { available.Add(p); } }
                if (available.Count == 0)
                {
                    Console.WriteLine("\n  No products in stock.");
                    return vaccine;
                }
                Console.WriteLine("\n  Products used in this treatment:");
                ShowProducts(available, false);
                int id = ReadInt("Product ID used (0 = none / done): ", 0, 9999);
                if (id == 0) { return vaccine; }
                Product chosen = FindProduct(products, id);
                if (chosen == null || chosen.Stock == 0)
                {
                    Console.WriteLine("  Product not found or out of stock.");
                    continue;
                }
                int qty = ReadInt("Quantity used (1-" + chosen.Stock + "): ", 1, chosen.Stock);
                chosen.Stock = chosen.Stock - qty;
                SaveProducts(products);

                string text = chosen.Name + " x" + qty;
                if (a.ProductsUsed == "") { a.ProductsUsed = text; }
                else { a.ProductsUsed = a.ProductsUsed + ", " + text; }
                a.ProductsCharge = a.ProductsCharge + chosen.Price * qty;
                if (chosen.Category == "Vaccine" && a.Service == ServiceType.Vaccination)
                {
                    a.Pet.AddVaccine(chosen.Name, DateTime.Today);
                    vaccine = true;
                }
                Console.WriteLine("  Added to the bill: " + text + " = PHP " + (chosen.Price * qty).ToString("N2"));
                if (chosen.Stock <= chosen.Reorder) { Console.WriteLine("  Note: " + chosen.Name + " is running low (" + chosen.Stock + " left)."); }
            }
        }

        private static void HistoryLookup()
        {
            Header("PATIENT HISTORY LOOKUP");
            Console.WriteLine("\n  All patients (" + clinic.Patients.Count + " in total):");
            ShowPatients(clinic.Patients);
            Console.WriteLine("\n  Search by pet ID, pet name, owner name, contact number or species.");
            List<Patient> found = clinic.SearchPatients(ReadString("Search: "));
            if (found.Count == 0) { Console.WriteLine("\n  No matching patients."); }
            else
            {
                Console.WriteLine("\n  Patients found:");
                ShowPatients(found);
            }

            foreach (Patient p in found)
            {
                Console.WriteLine("\n  History of " + p.Name + " (pet #" + p.Id + ")");
                List<string[]> rows = new List<string[]>();
                foreach (Appointment a in clinic.Appointments)
                {
                    if (a.Pet.Id != p.Id) { continue; }
                    string diagnosis = "";
                    string treatment = "";
                    string billed = "";
                    if (a.Status == AppointmentStatus.Completed || a.Status == AppointmentStatus.Treated)
                    {
                        diagnosis = Cut(a.Diagnosis, 15);
                        treatment = Cut(a.Treatment, 15);
                        billed = a.CalculateTotal().ToString("N2");
                    }
                    rows.Add(new string[] { a.Id.ToString(), a.Start.ToString("yyyy-MM-dd"), a.ServiceName(),
                                            a.ProviderName(), a.StatusText(), diagnosis, treatment, billed });
                }
                PrintTable(new string[] { "ID", "Date", "Service", "Doctor / Groomer", "Status", "Diagnosis", "Treatment", "Billed (PHP)" },
                           rows, new int[] { 0, 7 });
            }
            Pause();
        }

        private static void ReceptionistMenu()
        {
            Header("RECEPTIONIST LOGIN");
            List<string[]> rows = new List<string[]>();
            foreach (Staff st in clinic.Staffs)
            {
                if (st.Role == "Receptionist") { rows.Add(new string[] { st.Id.ToString(), st.Name }); }
            }
            PrintTable(new string[] { "ID", "Receptionist" }, rows, new int[] { 0 });
            if (rows.Count == 0)
            {
                Pause();
                return;
            }
            int id = ReadInt("\nYour staff ID (0 = go back): ", 0, 9999);
            if (id == 0) { return; }
            Staff me = clinic.FindStaff(id);
            if (me == null || me.Role != "Receptionist")
            {
                Console.WriteLine("  Receptionist not found.");
                Pause();
                return;
            }
            if (!CheckPassword(me.Pin, "PIN for " + me.Name + ": ", me.Name + " (Receptionist)")) { return; }

            while (true)
            {
                Header("RECEPTIONIST - " + me.Name);
                Console.WriteLine("  1. Book an appointment for a customer");
                Console.WriteLine("  2. A customer's appointments");
                Console.WriteLine("  3. Cancel a customer's appointment");
                Console.WriteLine("  4. Check a doctor's or groomer's availability");
                Console.WriteLine("  5. Sell products to a customer");
                Console.WriteLine("  6. View a customer's receipt");
                Console.WriteLine("  7. Collect payment (after the doctor's visit or a grooming)");
                Console.WriteLine("  8. Products and stock (view)");
                Console.WriteLine("  9. Clinic equipment (view)");
                Console.WriteLine("  10. Patient history lookup");
                Console.WriteLine("  11. Vaccination reminders (boosters due)");
                Console.WriteLine("  12. Schedule of a day");
                Console.WriteLine("  0. Logout");

                int choice = ReadInt("\nChoose: ", 0, 12);
                if (choice == 0) { return; }
                if (choice == 4) { CheckAvailability(); continue; }
                if (choice == 7) { CollectPayment(); continue; }
                if (choice == 8) { InventoryMenu(false); continue; }
                if (choice == 9) { EquipmentMenu(false); continue; }
                if (choice == 10) { HistoryLookup(); continue; }
                if (choice == 11) { VaccinationReminders(); continue; }
                if (choice == 12) { DaySchedule(); continue; }

                ShowCustomers();
                string owner = ReadString("Customer name: ");
                if (choice == 1) { SetAppointment(owner); }
                else if (choice == 2) { MyAppointments(owner); }
                else if (choice == 3) { CancelMine(owner); }
                else if (choice == 5) { ShopMenu(owner); }
                else { ViewMyReceipt(owner); }
            }
        }

        private static void ShowCustomers()
        {
            List<string> names = new List<string>();
            List<string[]> rows = new List<string[]>();
            foreach (Patient p in clinic.Patients)
            {
                if (names.Contains(p.Owner.ToLower())) { continue; }
                names.Add(p.Owner.ToLower());
                int pets = 0;
                foreach (Patient other in clinic.Patients)
                {
                    if (other.Owner.ToLower() == p.Owner.ToLower()) { pets++; }
                }
                rows.Add(new string[] { p.Owner, p.Contact, pets.ToString() });
            }
            Console.WriteLine("\n  Customers (" + rows.Count + "):");
            PrintTable(new string[] { "Customer", "Contact", "Pets" }, rows, new int[] { 2 });
            Console.WriteLine("  (A new customer? Just type the new name.)");
        }

        private static void CustomerMenu()
        {
            Header("CUSTOMER");
            string owner = ReadString("Your name: ");
            currentUser = "Customer " + owner;
            Log("Entered the customer menu");

            while (true)
            {
                Header("CUSTOMER - " + owner);
                int billCount = CountBills(owner);
                if (billCount > 0)
                {
                    Console.WriteLine("  *** You have " + billCount + " bill(s) to pay. Choose 9 to see the amount, then pay at the front desk. ***\n");
                }
                Console.WriteLine("  1. View services");
                Console.WriteLine("  2. View doctors");
                Console.WriteLine("  3. Set an appointment");
                Console.WriteLine("  4. My appointments");
                Console.WriteLine("  5. Cancel an appointment");
                Console.WriteLine("  6. View a receipt");
                Console.WriteLine("  7. Check a doctor's or groomer's availability");
                Console.WriteLine("  8. Shop (buy pet products)");
                Console.WriteLine("  9. My bill (amount to pay at the front desk)");
                Console.WriteLine("  0. Logout");

                int choice = ReadInt("\nChoose: ", 0, 9);
                if (choice == 1)
                {
                    Header("SERVICES");
                    ShowServices();
                    Pause();
                }
                else if (choice == 2)
                {
                    Header("OUR DOCTORS");
                    ShowVets("", "");
                    Pause();
                }
                else if (choice == 3) { SetAppointment(owner); }
                else if (choice == 4) { MyAppointments(owner); }
                else if (choice == 5) { CancelMine(owner); }
                else if (choice == 6) { ViewMyReceipt(owner); }
                else if (choice == 7) { CheckAvailability(); }
                else if (choice == 8) { ShopMenu(owner); }
                else if (choice == 9) { MyBill(owner); }
                else { return; }
            }
        }

        private static int CountBills(string owner)
        {
            int count = 0;
            foreach (Appointment a in clinic.Appointments)
            {
                if (IsMine(a, owner) && a.Status == AppointmentStatus.Treated) { count++; }
            }
            return count;
        }

        private static void MyBill(string owner)
        {
            Header("MY BILL");
            bool any = false;
            decimal totalDue = 0m;
            foreach (Appointment a in clinic.Appointments)
            {
                if (!IsMine(a, owner) || a.Status != AppointmentStatus.Treated) { continue; }
                any = true;
                Console.WriteLine(a.GetReceipt());
                Console.WriteLine("  >> TO PAY AT THE FRONT DESK: PHP " + a.GetBalance().ToString("N2") + "\n");
                totalDue = totalDue + a.GetBalance();
            }
            if (!any) { Console.WriteLine("  You have no unpaid bills."); }
            else
            {
                Console.WriteLine("  Total to pay: PHP " + totalDue.ToString("N2"));
                Console.WriteLine("  Please go to the receptionist. You pay there (Cash, GCash or Card) and get your receipt and change.");
            }
            Pause();
        }

        private static bool IsMine(Appointment a, string owner)
        {
            return a.Pet.Owner.ToLower() == owner.ToLower();
        }

        private static void MyAppointments(string owner)
        {
            Header("MY APPOINTMENTS");
            List<Appointment> mine = new List<Appointment>();
            foreach (Appointment a in clinic.Appointments)
            {
                if (IsMine(a, owner)) { mine.Add(a); }
            }
            if (mine.Count == 0) { Console.WriteLine("  You have no appointments."); }
            else { ShowAppointments(mine); }
            Pause();
        }

        private static Appointment PickMine(string owner, AppointmentStatus status, string title, string prompt)
        {
            Header(title);
            List<Appointment> list = new List<Appointment>();
            foreach (Appointment a in clinic.Appointments)
            {
                if (IsMine(a, owner) && a.Status == status) { list.Add(a); }
            }
            if (list.Count == 0)
            {
                Console.WriteLine("  None.");
                return null;
            }
            ShowAppointments(list);

            int number = ReadInt(prompt, 0, 9999);
            if (number == 0) { return null; }
            Appointment chosen = clinic.FindAppointment(number);
            if (chosen == null || !IsMine(chosen, owner) || chosen.Status != status)
            {
                Console.WriteLine("  No matching appointment with that ID.");
                return null;
            }
            return chosen;
        }

        private static void CancelMine(string owner)
        {
            Appointment a = PickMine(owner, AppointmentStatus.Scheduled, "CANCEL AN APPOINTMENT", "\nAppointment ID to cancel (0 = go back): ");
            if (a != null && ReadYesNo("  Cancel " + a.Pet.Name + "'s appointment? (y/n): "))
            {
                a.Status = AppointmentStatus.Cancelled;
                if (a.DepositPaid > 0m)
                {
                    Console.WriteLine("  The deposit of PHP " + a.DepositPaid.ToString("N2") + " is refunded to the customer (" + a.DepositMethod + ").");
                    a.DepositPaid = 0m;
                    a.DepositMethod = "";
                }
                clinic.Save();
                Log("Cancelled appointment #" + a.Id + " of " + a.Pet.Name);
                Console.WriteLine("  Appointment cancelled.");
            }
            Pause();
        }

        private static void ViewMyReceipt(string owner)
        {
            Appointment a = PickMine(owner, AppointmentStatus.Completed, "MY RECEIPTS", "\nAppointment ID to view the receipt (0 = go back): ");
            if (a != null) { Console.WriteLine("\n" + a.GetReceipt()); }
            Pause();
        }

        private static string ChooseGrooming()
        {
            string[] options = { "Nails", "Haircut", "Bathing" };
            string chosen = "";

            Console.WriteLine("\nGrooming services:");
            List<string[]> rows = new List<string[]>();
            for (int i = 0; i < options.Length; i++)
            {
                rows.Add(new string[] { (i + 1).ToString(), options[i], Appointment.GetGroomingFee(options[i]).ToString("N2") });
            }
            PrintTable(new string[] { "No.", "Grooming service", "Fee (PHP)" }, rows, new int[] { 0, 2 });

            while (chosen == "")
            {
                foreach (string option in options)
                {
                    if (ReadYesNo("Add " + option + "? (y/n): "))
                    {
                        if (chosen != "") { chosen = chosen + ";"; }
                        chosen = chosen + option;
                    }
                }
                if (chosen == "")
                {
                    Console.WriteLine("  You have not chosen any grooming service.");
                    if (ReadYesNo("Go back? (y/n): ")) { return ""; }
                }
            }
            return chosen;
        }

        private static string ChooseSurgery()
        {
            Console.WriteLine("\nSurgery types:");
            List<string[]> rows = new List<string[]>();
            rows.Add(new string[] { "1", "Neuter", "Male pets", Appointment.GetSurgeryFee("Neuter").ToString("N2") });
            rows.Add(new string[] { "2", "Spay", "Female pets", Appointment.GetSurgeryFee("Spay").ToString("N2") });
            PrintTable(new string[] { "No.", "Surgery", "For", "Fee (PHP)" }, rows, new int[] { 0, 3 });

            int type = ReadInt("Surgery type (0 = go back): ", 0, 2);
            if (type == 0) { return ""; }
            if (type == 1) { return "Neuter"; }
            return "Spay";
        }

        private static void ShowAvailability(Veterinarian vet, Staff groomer, DateTime day)
        {
            string who = "";
            if (vet != null) { who = "Dr. " + vet.Name; }
            else { who = groomer.Name + " (Groomer)"; }
            Console.WriteLine("\n  " + who + " on " + day.ToString("yyyy-MM-dd")
                              + " (clinic hours " + Store.Time(day.Date.AddHours(OpenHour)) + " - " + Store.Time(day.Date.AddHours(CloseHour)) + ")");
            List<string[]> rows = new List<string[]>();
            DateTime slot = day.Date.AddHours(OpenHour);
            DateTime closing = day.Date.AddHours(CloseHour);
            while (slot < closing)
            {
                string status = "Available";
                foreach (Appointment a in clinic.Appointments)
                {
                    if (a.IsWith(vet, groomer) && a.Status == AppointmentStatus.Scheduled && a.Overlaps(slot, 30)) { status = "Booked"; }
                }
                rows.Add(new string[] { Store.Time(slot) + " - " + Store.Time(slot.AddMinutes(30)), status });
                slot = slot.AddMinutes(30);
            }
            PrintTable(new string[] { "Time slot", "Status" }, rows, new int[0]);
        }

        private static void ShowGroomers()
        {
            List<string[]> rows = new List<string[]>();
            foreach (Staff st in clinic.Staffs)
            {
                if (st.Role == "Groomer") { rows.Add(new string[] { st.Id.ToString(), st.Name, st.Shift, st.Contact }); }
            }
            PrintTable(new string[] { "ID", "Groomer", "Shift", "Contact" }, rows, new int[] { 0 });
        }

        private static Staff PickGroomer()
        {
            Console.WriteLine("\nGroomers:");
            ShowGroomers();
            int id = ReadInt("Groomer ID (0 = go back): ", 0, 9999);
            if (id == 0) { return null; }
            Staff groomer = clinic.FindStaff(id);
            if (groomer == null || groomer.Role != "Groomer")
            {
                Console.WriteLine("  Groomer not found.");
                Pause();
                return null;
            }
            return groomer;
        }

        private static void CheckAvailability()
        {
            Header("AVAILABILITY");
            Console.WriteLine("  1. A doctor");
            Console.WriteLine("  2. A groomer");
            int kind = ReadInt("\nChoose (0 = go back): ", 0, 2);
            if (kind == 0) { return; }

            if (kind == 1)
            {
                ShowVets("", "");
                int doctorId = ReadInt("\nDoctor ID (0 = go back): ", 0, 9999);
                if (doctorId == 0) { return; }
                Veterinarian vet = clinic.FindVet(doctorId);
                if (vet == null) { Console.WriteLine("  Doctor not found."); }
                else { ShowAvailability(vet, null, ReadDate("Date (yyyy-MM-dd): ", "yyyy-MM-dd")); }
            }
            else
            {
                Staff groomer = PickGroomer();
                if (groomer == null) { return; }
                ShowAvailability(null, groomer, ReadDate("Date (yyyy-MM-dd): ", "yyyy-MM-dd"));
            }
            Pause();
        }

        private static void ShowServices()
        {
            List<string[]> rows = new List<string[]>();
            foreach (ServiceType s in Enum.GetValues(typeof(ServiceType)))
            {
                string fee = Appointment.GetServiceFee(s).ToString("N2");
                if (s == ServiceType.Grooming || s == ServiceType.Surgery) { fee = "see below"; }
                rows.Add(new string[] { ((int)s).ToString(), s.ToString(), fee });
            }
            PrintTable(new string[] { "No.", "Service", "Fee (PHP)" }, rows, new int[] { 0, 2 });
            Console.WriteLine("  Grooming: choose any of Nails (PHP " + Appointment.GetGroomingFee("Nails").ToString("N2")
                              + "), Haircut (PHP " + Appointment.GetGroomingFee("Haircut").ToString("N2")
                              + "), Bathing (PHP " + Appointment.GetGroomingFee("Bathing").ToString("N2") + ").");
            Console.WriteLine("  Surgery: Neuter for male pets (PHP " + Appointment.GetSurgeryFee("Neuter").ToString("N2")
                              + "), Spay for female pets (PHP " + Appointment.GetSurgeryFee("Spay").ToString("N2") + ").");
        }

        private static Patient RegisterPet(string owner)
        {
            Console.WriteLine("\n  Registering a new pet for " + owner + ":");
            Console.WriteLine("  1. Dog");
            Console.WriteLine("  2. Cat");
            Console.WriteLine("  3. Exotic Pet");
            int type = ReadInt("Species: ", 1, 3);
            string name = ReadString("Pet name: ");
            int age = ReadInt("Age (years): ", 0, 100);
            string contact = ReadString("Contact number of " + owner + ": ");
            int id = clinic.NextPatientId();

            Patient p;
            if (type == 1) { p = new Dog(id, name, age, owner, contact, ReadString("Breed: "), ReadDouble("Weight (kg): ")); }
            else if (type == 2) { p = new Cat(id, name, age, owner, contact, ReadYesNo("Indoor cat? (y/n): ")); }
            else { p = new ExoticPet(id, name, age, owner, contact, ReadString("Animal type (e.g. Rabbit, Parrot): ")); }

            clinic.Patients.Add(p);
            clinic.Save();
            Console.WriteLine("\n  Registered! Pet ID is #" + id + ".");
            return p;
        }

        private static void SetAppointment(string owner)
        {
            Header("SET APPOINTMENT");
            List<Patient> mine = new List<Patient>();
            foreach (Patient p in clinic.Patients)
            {
                if (p.Owner.ToLower() == owner.ToLower()) { mine.Add(p); }
            }
            if (mine.Count > 0) { ShowPatients(mine); }

            int id = 0;
            if (mine.Count > 0) { id = ReadInt("\nPet ID (0 = register a new pet): ", 0, 9999); }
            Patient pet = null;
            foreach (Patient p in mine) { if (p.Id == id) { pet = p; } }
            if (id != 0 && pet == null)
            {
                Console.WriteLine("  That pet is not registered under the name " + owner + ".");
                Pause();
                return;
            }
            if (pet == null) { pet = RegisterPet(owner); }

            Console.WriteLine("\nServices:");
            ShowServices();
            int serviceNumber = ReadInt("Service (0 = go back): ", 0, 5);
            if (serviceNumber == 0) { return; }
            ServiceType service = (ServiceType)serviceNumber;
            string subService = "";
            string surgery = "";
            if (service == ServiceType.Grooming)
            {
                subService = ChooseGrooming();
                if (subService == "") { return; }
            }
            else if (service == ServiceType.Surgery)
            {
                subService = ChooseSurgery();
                if (subService == "") { return; }
                surgery = subService;
            }

            Veterinarian vet = null;
            Staff groomer = null;
            if (service == ServiceType.Grooming)
            {
                groomer = PickGroomer();
                if (groomer == null) { return; }
            }
            else
            {
                if (pet.Kind() == "Exotic") { Console.WriteLine("\n  " + pet.Name + " is an exotic pet, so only the " + ExoticSpecialty + " doctor can be booked."); }
                else { Console.WriteLine("\n  " + pet.Name + " is a " + pet.Kind().ToLower() + ", so the " + ExoticSpecialty + " doctor is not in the list."); }
                Console.WriteLine("\nDoctors:");
                ShowVets(surgery, pet.Kind());
                int doctorId = ReadInt("Doctor ID (0 = go back): ", 0, 9999);
                if (doctorId == 0) { return; }
                vet = clinic.FindVet(doctorId);
                if (vet == null || (surgery != "" && !vet.CanDo(surgery)) || !DoctorTreats(vet, pet.Kind()))
                {
                    Console.WriteLine("  Doctor not found (or that doctor cannot treat this pet or do this surgery).");
                    Pause();
                    return;
                }
            }

            DateTime day = ReadDate("\nDate (yyyy-MM-dd): ", "yyyy-MM-dd");
            ShowAvailability(vet, groomer, day);
            DateTime start = day.Date + ReadTime("Start time (e.g. 9:30 AM): ").TimeOfDay;
            int minutes = ReadInt("Duration in minutes: ", 5, 480);

            if (start < DateTime.Now)
            {
                Console.WriteLine("\n  That time has already passed. Please choose a time from now on.");
                Pause();
                return;
            }
            if (start.TimeOfDay < TimeSpan.FromHours(OpenHour) || start.AddMinutes(minutes) > day.Date.AddHours(CloseHour))
            {
                Console.WriteLine("\n  The clinic is open from " + Store.Time(day.Date.AddHours(OpenHour)) + " to " + Store.Time(day.Date.AddHours(CloseHour))
                                  + ". The appointment must start and end within those hours.");
                Pause();
                return;
            }

            string error;
            Appointment appt = clinic.Book(pet, vet, groomer, start, minutes, service, out error);
            if (appt == null) { Console.WriteLine("\n  CONFLICT: " + error + "\n  Please choose a different time or a different doctor / groomer."); }
            else
            {
                appt.SubServices = subService;
                if (appt.GetDeposit() > 0m && !TakeDeposit(appt))
                {
                    appt.Status = AppointmentStatus.Cancelled;
                    clinic.Save();
                    Console.WriteLine("\n  The deposit was not paid, so the surgery was not booked.");
                    Pause();
                    return;
                }
                clinic.Save();
                Log("Booked appointment #" + appt.Id + ": " + appt.ServiceName() + " for " + pet.Name + " (" + owner + ") with " + appt.ProviderName());
                Console.WriteLine("\n  Booked! " + appt);
            }
            Pause();
        }

        private static List<Product> LoadProducts()
        {
            List<Product> products = new List<Product>();
            foreach (string line in Store.Read("products.txt"))
            {
                try
                {
                    string[] f = line.Split('|');
                    products.Add(new Product(int.Parse(f[0]), f[1], f[2], decimal.Parse(f[3], Store.Inv), decimal.Parse(f[4], Store.Inv),
                        int.Parse(f[5]), int.Parse(f[6]), f[7]));
                }
                catch (Exception) { Console.WriteLine("  Skipped bad line in products.txt (fix it in the file): " + line); }
            }
            return products;
        }

        private static void SaveProducts(List<Product> products)
        {
            List<string> lines = new List<string>();
            foreach (Product p in products) { lines.Add(p.ToLine()); }
            Store.Write("products.txt", lines);
        }

        private static Product FindProduct(List<Product> products, int id)
        {
            foreach (Product p in products) { if (p.Id == id) { return p; } }
            return null;
        }

        private static int NextProductId(List<Product> products)
        {
            int max = 0;
            foreach (Product p in products) { if (p.Id > max) { max = p.Id; } }
            return max + 1;
        }

        private static List<Purchase> LoadPurchases()
        {
            List<Purchase> purchases = new List<Purchase>();
            foreach (string line in Store.Read("purchases.txt"))
            {
                try
                {
                    string[] f = line.Split('|');
                    purchases.Add(new Purchase(DateTime.ParseExact(f[0], "yyyy-MM-dd", Store.Inv), f[1], int.Parse(f[2]), decimal.Parse(f[3], Store.Inv), f[4]));
                }
                catch (Exception) { Console.WriteLine("  Skipped bad line in purchases.txt (fix it in the file): " + line); }
            }
            return purchases;
        }

        private static void SavePurchases(List<Purchase> purchases)
        {
            List<string> lines = new List<string>();
            foreach (Purchase pu in purchases)
            {
                lines.Add(pu.Date.ToString("yyyy-MM-dd", Store.Inv) + "|" + pu.ProductName + "|" + pu.Qty + "|" + pu.UnitCost.ToString("F2", Store.Inv) + "|" + pu.Supplier);
            }
            Store.Write("purchases.txt", lines);
        }

        private static void SeedProducts()
        {
            List<Product> products = new List<Product>();
            products.Add(new Product(1, "Rabies Vaccine", "Vaccine", 250m, 350m, 30, 10, "PetMed Supply"));
            products.Add(new Product(2, "5-in-1 Vaccine", "Vaccine", 300m, 450m, 25, 10, "PetMed Supply"));
            products.Add(new Product(3, "Dewormer Tablets", "Medicine", 40m, 80m, 60, 20, "PetMed Supply"));
            SaveProducts(products);
        }

        private static void SeedPurchases()
        {
            List<Product> products = LoadProducts();
            List<Purchase> purchases = new List<Purchase>();
            if (products.Count == 0) { SavePurchases(purchases); return; }
            for (int year = 2023; year <= 2026; year++)
            {
                for (int month = 1; month <= 12; month++)
                {
                    DateTime day = new DateTime(year, month, 3);
                    if (day > DateTime.Today) { continue; }
                    foreach (Product p in products)
                    {
                        int qty = p.Reorder * (5 + month % 3);
                        if (qty > 0) { purchases.Add(new Purchase(day, p.Name, qty, p.Cost, p.Supplier)); }
                    }
                }
            }
            SavePurchases(purchases);
        }

        private static void ShowLowStock(List<Product> products)
        {
            List<string> alerts = new List<string>();
            foreach (Product p in products)
            {
                if (p.Status() == "OUT") { alerts.Add(p.Name + " (OUT)"); }
                else if (p.Status() == "LOW") { alerts.Add(p.Name + " (" + p.Stock + " left)"); }
            }
            if (alerts.Count > 0) { Console.WriteLine("\n  RESTOCK NEEDED: " + string.Join(", ", alerts)); }
        }

        private static void ShowProducts(List<Product> products, bool admin)
        {
            List<string[]> rows = new List<string[]>();
            foreach (Product p in products)
            {
                if (admin)
                {
                    rows.Add(new string[] { p.Id.ToString(), p.Name, p.Category, p.Cost.ToString("N2"), p.Price.ToString("N2"), p.Stock.ToString(), p.Reorder.ToString(), p.Status(), p.Supplier });
                }
                else
                {
                    rows.Add(new string[] { p.Id.ToString(), p.Name, p.Category, p.Price.ToString("N2"), p.Stock.ToString(), p.Status() });
                }
            }
            if (admin) { PrintTable(new string[] { "ID", "Product", "Category", "Cost", "Price", "Stock", "Reorder at", "Status", "Supplier" }, rows, new int[] { 0, 3, 4, 5, 6 }); }
            else { PrintTable(new string[] { "ID", "Product", "Category", "Price", "Stock", "Status" }, rows, new int[] { 0, 3, 4 }); }
        }

        private static void InventoryMenu(bool isAdmin)
        {
            while (true)
            {
                Header("PRODUCTS AND STOCK");
                List<Product> products = LoadProducts();
                ShowProducts(products, isAdmin);
                ShowLowStock(products);
                if (!isAdmin)
                {
                    if (!SearchProducts(products, false)) { return; }
                    continue;
                }
                Console.WriteLine("\n  1. Buy stock from a supplier");
                Console.WriteLine("  2. Add a new product");
                Console.WriteLine("  3. Edit a product (price, reorder level, supplier)");
                Console.WriteLine("  4. Remove a product");
                Console.WriteLine("  5. Purchase history");
                Console.WriteLine("  6. Search products");
                Console.WriteLine("  0. Back");

                int choice = ReadInt("\nChoose: ", 0, 6);
                if (choice == 0) { return; }
                if (choice == 1) { BuyStock(products); }
                else if (choice == 2) { AddProduct(products); }
                else if (choice == 5) { ShowPurchases(); }
                else if (choice == 6) { SearchProducts(products, true); }
                else if (products.Count == 0)
                {
                    Console.WriteLine("  No products yet.");
                    Pause();
                }
                else if (choice == 3) { EditProduct(products); }
                else { RemoveProduct(products); }
            }
        }

        private static bool SearchProducts(List<Product> products, bool isAdmin)
        {
            string word = Input("\n  Search products by name, category, supplier or status like LOW (Enter = go back): ");
            if (word == "") { return false; }
            List<Product> found = new List<Product>();
            foreach (Product p in products)
            {
                if (Contains(p.Name, word) || Contains(p.Category, word) || Contains(p.Supplier, word) || Contains(p.Status(), word))
                {
                    found.Add(p);
                }
            }
            Header("PRODUCTS - SEARCH: " + word);
            if (found.Count == 0) { Console.WriteLine("\n  No products match \"" + word + "\"."); }
            else { ShowProducts(found, isAdmin); }
            Pause();
            return true;
        }

        private static bool Contains(string text, string word)
        {
            return text.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static void BuyStock(List<Product> products)
        {
            Console.WriteLine("\n  Business money: PHP " + BusinessMoney().ToString("N2"));
            int id = ReadInt("\nProduct ID to buy (0 = go back): ", 0, 9999);
            if (id == 0) { return; }
            Product p = FindProduct(products, id);
            if (p == null)
            {
                Console.WriteLine("  Product not found.");
                Pause();
                return;
            }

            List<string> suppliers = new List<string>();
            List<decimal> prices = new List<decimal>();
            suppliers.Add(p.Supplier);
            prices.Add(p.Cost);
            AddProductOffers(p.Name, suppliers, prices);
            Console.WriteLine("\n  " + p.Name + " (in stock: " + p.Stock + ")");
            string supplier;
            decimal unitCost;
            ChooseSupplier(suppliers, prices, out supplier, out unitCost);

            int qty = ReadInt("Quantity to buy: ", 1, 100000);
            decimal total = qty * unitCost;
            if (!CanAfford(total)) { return; }
            decimal before = BusinessMoney();
            Console.WriteLine("\n  Buy " + qty + " x " + p.Name + " at PHP " + unitCost.ToString("N2") + " each = PHP " + total.ToString("N2") + " from " + supplier);
            Console.WriteLine("  Business money: PHP " + before.ToString("N2") + "  ->  PHP " + (before - total).ToString("N2"));
            if (!ReadYesNo("  Confirm the purchase? (y/n): ")) { return; }

            p.Stock = p.Stock + qty;
            p.Cost = unitCost;
            p.Supplier = supplier;
            SaveProducts(products);

            List<Purchase> purchases = LoadPurchases();
            purchases.Add(new Purchase(DateTime.Today, p.Name, qty, unitCost, supplier));
            SavePurchases(purchases);
            Log("Bought " + qty + " x " + p.Name + " for PHP " + total.ToString("N2") + " from " + supplier);
            Console.WriteLine("\n  Bought " + qty + " x " + p.Name + " for PHP " + total.ToString("N2") + ". Stock is now " + p.Stock + ".");
            Console.WriteLine("  Business money now: PHP " + BusinessMoney().ToString("N2"));
            Pause();
        }

        private static void AddProduct(List<Product> products)
        {
            Console.WriteLine("\n  Business money: PHP " + BusinessMoney().ToString("N2"));
            Console.WriteLine("\n  Category: 1. Vaccine  2. Medicine  3. Pet Food  4. Grooming  5. Accessories");
            int c = ReadInt("Category (0 = go back): ", 0, 5);
            if (c == 0) { return; }
            string[] categories = { "", "Vaccine", "Medicine", "Pet Food", "Grooming", "Accessories" };

            string name = "";
            decimal cost = 0m;
            decimal price = 0m;
            int reorder = 0;
            string supplier = "";
            int pick = 0;

            List<string[]> catalog = LoadProductCatalog(categories[c], products);
            if (catalog.Count > 0)
            {
                Console.WriteLine("\n  " + categories[c] + " products you can add:");
                for (int i = 0; i < catalog.Count; i++)
                {
                    string[] f = catalog[i];
                    Console.WriteLine("  " + (i + 1).ToString().PadLeft(2) + ". " + f[1].PadRight(30) + ("sells at PHP " + decimal.Parse(f[2], Store.Inv).ToString("N2")).PadLeft(22));
                }
                Console.WriteLine("  " + (catalog.Count + 1).ToString().PadLeft(2) + ". Other product (type the details myself)");
                pick = ReadInt("Product (0 = go back): ", 0, catalog.Count + 1);
                if (pick == 0) { return; }
            }

            if (pick >= 1 && pick <= catalog.Count)
            {
                string[] f = catalog[pick - 1];
                name = f[1];
                price = decimal.Parse(f[2], Store.Inv);
                reorder = int.Parse(f[3]);
                List<string> suppliers = new List<string>();
                List<decimal> costs = new List<decimal>();
                suppliers.Add(f[4]); costs.Add(decimal.Parse(f[5], Store.Inv));
                suppliers.Add(f[6]); costs.Add(decimal.Parse(f[7], Store.Inv));
                Console.WriteLine("\n  " + name + " (selling price PHP " + price.ToString("N2") + ")");
                ChooseSupplier(suppliers, costs, out supplier, out cost);
            }
            else
            {
                name = ReadString("Product name: ");
                cost = (decimal)ReadDouble("Cost per unit (PHP): ");
                price = (decimal)ReadDouble("Selling price per unit (PHP): ");
                reorder = ReadInt("Reorder level (warn when stock is at or below): ", 0, 100000);
                supplier = ReadString("Supplier = the company you buy it from (example: PetMed Supply): ");
            }

            int stock = ReadInt("Quantity bought now (0 for none): ", 0, 100000);
            if (stock > 0 && !CanAfford(stock * cost)) { return; }

            products.Add(new Product(NextProductId(products), name, categories[c], cost, price, stock, reorder, supplier));
            SaveProducts(products);
            if (stock > 0)
            {
                List<Purchase> purchases = LoadPurchases();
                purchases.Add(new Purchase(DateTime.Today, name, stock, cost, supplier));
                SavePurchases(purchases);
                Console.WriteLine("  PHP " + (stock * cost).ToString("N2") + " was taken from the business money.");
            }
            Log("Added product " + name + " (price PHP " + price.ToString("N2") + ", stock " + stock + ")");
            Console.WriteLine("  Product added.");
            Pause();
        }

        private static void EditProduct(List<Product> products)
        {
            int id = ReadInt("\nProduct ID to edit (0 = go back): ", 0, 9999);
            if (id == 0) { return; }
            Product p = FindProduct(products, id);
            if (p == null)
            {
                Console.WriteLine("  Product not found.");
                Pause();
                return;
            }
            Console.WriteLine("  1. Selling price   2. Reorder level   3. Supplier");
            int field = ReadInt("Change (0 = go back): ", 0, 3);
            if (field == 0) { return; }
            if (field == 1) { p.Price = (decimal)ReadDouble("New selling price (PHP): "); }
            else if (field == 2) { p.Reorder = ReadInt("New reorder level: ", 0, 100000); }
            else
            {
                List<string> suppliers = new List<string>();
                foreach (Product other in products)
                {
                    if (!suppliers.Contains(other.Supplier)) { suppliers.Add(other.Supplier); }
                }
                p.Supplier = PickOrType("New supplier", suppliers, "New supplier: ");
            }
            SaveProducts(products);
            Log("Changed product " + p.Name + ": price PHP " + p.Price.ToString("N2") + ", reorder level " + p.Reorder + ", supplier " + p.Supplier);
            Console.WriteLine("  Saved.");
            Pause();
        }

        private static void RemoveProduct(List<Product> products)
        {
            int id = ReadInt("\nProduct ID to remove (0 = go back): ", 0, 9999);
            if (id == 0) { return; }
            Product p = FindProduct(products, id);
            if (p == null)
            {
                Console.WriteLine("  Product not found.");
                Pause();
                return;
            }
            if (ReadYesNo("  Remove " + p.Name + "? (y/n): "))
            {
                products.Remove(p);
                SaveProducts(products);
                Log("Removed product " + p.Name);
                Console.WriteLine("  Removed.");
            }
            Pause();
        }

        private static void ShowPurchases()
        {
            Header("PURCHASE HISTORY (latest 20)");
            List<Purchase> purchases = LoadPurchases();
            List<string[]> rows = new List<string[]>();
            int start = purchases.Count - 20;
            if (start < 0) { start = 0; }
            for (int i = purchases.Count - 1; i >= start; i--)
            {
                Purchase pu = purchases[i];
                rows.Add(new string[] { pu.Date.ToString("yyyy-MM-dd"), pu.ProductName, pu.Qty.ToString(), pu.UnitCost.ToString("N2"), pu.Total().ToString("N2"), pu.Supplier });
            }
            PrintTable(new string[] { "Date", "Product", "Qty", "Unit cost", "Total (PHP)", "Supplier" }, rows, new int[] { 2, 3, 4 });
            Pause();
        }

        private static List<Equipment> LoadEquipment()
        {
            List<Equipment> items = new List<Equipment>();
            foreach (string line in Store.Read("equipment.txt"))
            {
                try
                {
                    string[] f = line.Split('|');
                    items.Add(new Equipment(int.Parse(f[0]), f[1], f[2], int.Parse(f[3]), decimal.Parse(f[4], Store.Inv),
                        DateTime.ParseExact(f[5], "yyyy-MM-dd", Store.Inv), f[6], f[7]));
                }
                catch (Exception) { Console.WriteLine("  Skipped bad line in equipment.txt (fix it in the file): " + line); }
            }
            return items;
        }

        private static void SaveEquipment(List<Equipment> items)
        {
            List<string> lines = new List<string>();
            foreach (Equipment e in items) { lines.Add(e.ToLine()); }
            Store.Write("equipment.txt", lines);
        }

        private static Equipment FindEquipment(List<Equipment> items, int id)
        {
            foreach (Equipment e in items) { if (e.Id == id) { return e; } }
            return null;
        }

        private static int NextEquipmentId(List<Equipment> items)
        {
            int max = 0;
            foreach (Equipment e in items) { if (e.Id > max) { max = e.Id; } }
            return max + 1;
        }

        private static void SeedEquipment()
        {
            List<Equipment> items = new List<Equipment>();
            items.Add(new Equipment(1, "Digital X-Ray Machine", "Diagnostic", 1, 450000m, new DateTime(2022, 6, 15), "Good", "Radiology Room"));
            items.Add(new Equipment(2, "Lead Apron and Thyroid Shield", "Diagnostic", 4, 6000m, new DateTime(2022, 6, 15), "Good", "Radiology Room"));
            items.Add(new Equipment(3, "Ultrasound Machine", "Diagnostic", 1, 180000m, new DateTime(2022, 6, 15), "Good", "Exam Room 1"));
            SaveEquipment(items);
        }

        private static void ShowEquipmentAlerts(List<Equipment> items)
        {
            List<string> alerts = new List<string>();
            foreach (Equipment e in items)
            {
                if (e.Condition != "Good") { alerts.Add(e.Name + " (" + e.Condition + ")"); }
            }
            if (alerts.Count > 0) { Console.WriteLine("\n  EQUIPMENT NEEDS ATTENTION: " + string.Join(", ", alerts)); }
        }

        private static void ShowEquipment(List<Equipment> items, bool admin)
        {
            List<string[]> rows = new List<string[]>();
            decimal total = 0m;
            foreach (Equipment e in items)
            {
                total = total + e.TotalValue();
                if (admin)
                {
                    rows.Add(new string[] { e.Id.ToString(), e.Name, e.Category, e.Qty.ToString(), e.UnitCost.ToString("N2"), e.TotalValue().ToString("N2"),
                                            e.DateBought.ToString("yyyy-MM-dd"), e.Condition, e.Location });
                }
                else
                {
                    rows.Add(new string[] { e.Id.ToString(), e.Name, e.Category, e.Qty.ToString(), e.Condition, e.Location });
                }
            }
            if (admin) { PrintTable(new string[] { "ID", "Equipment", "Category", "Qty", "Unit cost", "Value", "Bought", "Condition", "Location" }, rows, new int[] { 0, 3, 4, 5 }); }
            else { PrintTable(new string[] { "ID", "Equipment", "Category", "Qty", "Condition", "Location" }, rows, new int[] { 0, 3 }); }
            if (admin) { Console.WriteLine("\n  Total value of the equipment: PHP " + total.ToString("N2")); }
        }

        private static void EquipmentMenu(bool isAdmin)
        {
            while (true)
            {
                Header("CLINIC EQUIPMENT");
                List<Equipment> items = LoadEquipment();
                ShowEquipment(items, isAdmin);
                ShowEquipmentAlerts(items);
                if (!isAdmin)
                {
                    if (!SearchEquipment(items, false)) { return; }
                    continue;
                }
                Console.WriteLine("\n  1. Buy new equipment");
                Console.WriteLine("  2. Record a repair (the cost depends on the condition)");
                Console.WriteLine("  3. Change the condition");
                Console.WriteLine("  4. Move to another room");
                Console.WriteLine("  5. Remove equipment (sold or thrown away)");
                Console.WriteLine("  6. Search equipment");
                Console.WriteLine("  0. Back");

                int choice = ReadInt("\nChoose: ", 0, 6);
                if (choice == 0) { return; }
                if (choice == 1) { BuyEquipment(items); }
                else if (choice == 6) { SearchEquipment(items, true); }
                else if (items.Count == 0)
                {
                    Console.WriteLine("  No equipment yet.");
                    Pause();
                }
                else if (choice == 2) { RepairEquipment(items); }
                else if (choice == 3) { ChangeCondition(items); }
                else if (choice == 4) { MoveEquipment(items); }
                else { RemoveEquipment(items); }
            }
        }

        private static bool SearchEquipment(List<Equipment> items, bool isAdmin)
        {
            string word = Input("\n  Search equipment by name, category, room or condition like Repair (Enter = go back): ");
            if (word == "") { return false; }
            List<Equipment> found = new List<Equipment>();
            foreach (Equipment e in items)
            {
                if (Contains(e.Name, word) || Contains(e.Category, word) || Contains(e.Condition, word) || Contains(e.Location, word))
                {
                    found.Add(e);
                }
            }
            Header("EQUIPMENT - SEARCH: " + word);
            if (found.Count == 0) { Console.WriteLine("\n  No equipment matches \"" + word + "\"."); }
            else { ShowEquipment(found, isAdmin); }
            Pause();
            return true;
        }

        private static Equipment PickEquipment(List<Equipment> items, string prompt)
        {
            int id = ReadInt(prompt, 0, 9999);
            if (id == 0) { return null; }
            Equipment e = FindEquipment(items, id);
            if (e == null)
            {
                Console.WriteLine("  Equipment not found.");
                Pause();
            }
            return e;
        }

        private static string[] equipmentCatalog =
        {
            "Diagnostic|Portable X-Ray Unit|Radiology Room|MedEquip Philippines|320000|BioMed Trading|339200",
            "Diagnostic|Digital Dental X-Ray Sensor|Surgery Room|MedEquip Philippines|95000|BioMed Trading|89300",
            "Diagnostic|Portable Ultrasound Scanner|Exam Room 1|BioMed Trading|150000|MedEquip Philippines|159000",
            "Diagnostic|Blood Glucose Meter|Exam Rooms|BioMed Trading|3500|MedEquip Philippines|3290",
            "Diagnostic|Digital Stethoscope|Exam Rooms|VetTech Supplies|9500|MedEquip Philippines|10070",
            "Diagnostic|Digital Thermometer|Exam Rooms|VetTech Supplies|500|MedEquip Philippines|470",
            "Diagnostic|Pet Weighing Scale|Reception|VetTech Supplies|3500|MedEquip Philippines|3710",
            "Diagnostic|Wood's Lamp|Exam Room 1|BioMed Trading|6000|MedEquip Philippines|5640",
            "Surgical|Surgical Instrument Set|Surgery Room|SurgiCare Supply|12000|MedEquip Philippines|12720",
            "Surgical|Surgical Light|Surgery Room|SurgiCare Supply|40000|MedEquip Philippines|37600",
            "Surgical|Surgical Table|Surgery Room|SurgiCare Supply|45000|MedEquip Philippines|47700",
            "Surgical|Anesthesia Machine|Surgery Room|MedEquip Philippines|200000|SurgiCare Supply|188000",
            "Surgical|Patient Monitor|Surgery Room|MedEquip Philippines|95000|SurgiCare Supply|100700",
            "Surgical|Suction Machine|Surgery Room|SurgiCare Supply|28000|MedEquip Philippines|26320",
            "Surgical|Dental Scaler|Surgery Room|MedEquip Philippines|40000|SurgiCare Supply|42400",
            "Surgical|Autoclave Sterilizer|Surgery Room|SurgiCare Supply|35000|MedEquip Philippines|32900",
            "Laboratory|Microscope|Laboratory|BioMed Trading|25000|LabWorld Philippines|26500",
            "Laboratory|Blood Analyzer|Laboratory|BioMed Trading|120000|LabWorld Philippines|112800",
            "Laboratory|Centrifuge|Laboratory|BioMed Trading|30000|LabWorld Philippines|31800",
            "Laboratory|Urine Analyzer|Laboratory|BioMed Trading|45000|LabWorld Philippines|42300",
            "Laboratory|Vaccine Refrigerator|Laboratory|MedEquip Philippines|28000|BioMed Trading|29680",
            "Laboratory|Incubator|Laboratory|BioMed Trading|55000|LabWorld Philippines|51700",
            "Ward|Kennel Cage|Recovery Ward|PetCare Equipment Co.|6000|VetTech Supplies|6360",
            "Ward|Oxygen Cage|Recovery Ward|PetCare Equipment Co.|70000|VetTech Supplies|65800",
            "Ward|Heat Lamp and Warming Pad|Recovery Ward|PetCare Equipment Co.|3500|VetTech Supplies|3710",
            "Ward|Pet Carrier|Storage|PetCare Equipment Co.|1800|VetTech Supplies|1690",
            "Ward|IV Infusion Pump|Recovery Ward|MedEquip Philippines|30000|PetCare Equipment Co.|31800",
            "Ward|Pet Stretcher|Storage|PetCare Equipment Co.|7500|VetTech Supplies|7050",
            "Grooming|Grooming Table|Grooming Area|GroomPro Supply|9000|PetGlow Supplies|9540",
            "Grooming|Pet Dryer|Grooming Area|GroomPro Supply|6000|PetGlow Supplies|5640",
            "Grooming|Grooming Clipper Set|Grooming Area|GroomPro Supply|5500|PetGlow Supplies|5830",
            "Grooming|Bathing Tub|Grooming Area|GroomPro Supply|12000|PetGlow Supplies|11280",
            "Grooming|Nail Grinder|Grooming Area|GroomPro Supply|2500|PetGlow Supplies|2650",
            "Office|Computer and Printer|Reception|OfficeHub Trading|35000|CompuWorld Trading|32900",
            "Office|Cash Register and Receipt Printer|Reception|OfficeHub Trading|15000|CompuWorld Trading|15900",
            "Office|Air Conditioner|Whole clinic|OfficeHub Trading|28000|CompuWorld Trading|26320",
            "Office|Filing Cabinet|Reception|OfficeHub Trading|6500|CompuWorld Trading|6890",
            "Office|Waiting Area Chairs (set)|Reception|OfficeHub Trading|9000|CompuWorld Trading|8460"
        };

        private static string[] productCatalog =
        {
            "Vaccine|Rabies Vaccine|350|10|PetMed Supply|250|Vet Health Distributors|270",
            "Vaccine|5-in-1 Vaccine|450|10|PetMed Supply|300|Vet Health Distributors|280",
            "Medicine|Dewormer Tablets|80|20|PetMed Supply|40|Vet Health Distributors|45",
            "Medicine|Amoxicillin Antibiotic|220|15|VetPharma Inc.|120|MediVet Wholesale|115",
            "Medicine|Flea and Tick Drops|320|8|VetPharma Inc.|180|MediVet Wholesale|195",
            "Pet Food|Dog Food 1kg|180|15|Happy Paws Trading|120|PetWorld Wholesale|115",
            "Pet Food|Cat Food 1kg|190|15|Happy Paws Trading|130|PetWorld Wholesale|140",
            "Grooming|Pet Shampoo 250ml|160|10|Happy Paws Trading|90|PetWorld Wholesale|85",
            "Accessories|Dog Collar|140|8|Happy Paws Trading|70|PetWorld Wholesale|75",
            "Accessories|Cat Litter 5kg|320|10|Happy Paws Trading|200|PetWorld Wholesale|190",
            "Medicine|Pet Vitamins|200|10|VetPharma Inc.|110|MediVet Wholesale|120",
            "Vaccine|Kennel Cough Vaccine|500|10|PetMed Supply|350|Vet Health Distributors|330",
            "Vaccine|Feline 4-in-1 Vaccine|480|10|PetMed Supply|320|Vet Health Distributors|345",
            "Vaccine|Leptospirosis Vaccine|420|10|PetMed Supply|280|Vet Health Distributors|265",
            "Medicine|Ivermectin Injection|170|10|VetPharma Inc.|90|MediVet Wholesale|95",
            "Medicine|Meloxicam Pain Relief|260|10|VetPharma Inc.|150|MediVet Wholesale|140",
            "Medicine|Eye Drops|130|10|VetPharma Inc.|70|MediVet Wholesale|75",
            "Medicine|Ear Cleaner|150|10|VetPharma Inc.|85|MediVet Wholesale|80",
            "Medicine|Probiotic Powder|200|10|VetPharma Inc.|110|MediVet Wholesale|120",
            "Medicine|Wound Spray|170|8|VetPharma Inc.|95|MediVet Wholesale|90",
            "Pet Food|Dog Food 5kg|780|10|Happy Paws Trading|550|PetWorld Wholesale|595",
            "Pet Food|Cat Food 5kg|830|10|Happy Paws Trading|600|PetWorld Wholesale|565",
            "Pet Food|Puppy Food 1kg|210|12|Happy Paws Trading|140|PetWorld Wholesale|150",
            "Pet Food|Kitten Food 1kg|220|12|Happy Paws Trading|150|PetWorld Wholesale|140",
            "Pet Food|Rabbit Pellets 1kg|170|8|Happy Paws Trading|110|PetWorld Wholesale|120",
            "Pet Food|Hamster Food 500g|100|8|Happy Paws Trading|60|PetWorld Wholesale|55",
            "Pet Food|Bird Seed Mix 1kg|140|8|Happy Paws Trading|90|PetWorld Wholesale|95",
            "Grooming|Pet Conditioner 250ml|170|10|PetGlow Supplies|95|Happy Paws Trading|90",
            "Grooming|Dry Shampoo 200ml|180|8|PetGlow Supplies|100|Happy Paws Trading|110",
            "Grooming|Ear Wipes (pack)|110|10|PetGlow Supplies|60|Happy Paws Trading|55",
            "Grooming|Pet Nail Clipper|130|8|PetGlow Supplies|70|Happy Paws Trading|75",
            "Grooming|Flea Comb|80|8|PetGlow Supplies|40|Happy Paws Trading|40",
            "Accessories|Dog Leash|170|8|Happy Paws Trading|90|PetWorld Wholesale|95",
            "Accessories|Cat Collar with Bell|100|8|Happy Paws Trading|50|PetWorld Wholesale|45",
            "Accessories|Pet Food Bowl|120|10|Happy Paws Trading|60|PetWorld Wholesale|65",
            "Accessories|Cat Scratching Post|420|5|Happy Paws Trading|250|PetWorld Wholesale|235",
            "Accessories|Dog Chew Toy|90|10|Happy Paws Trading|45|PetWorld Wholesale|50",
            "Accessories|Pet Bed (medium)|600|5|Happy Paws Trading|350|PetWorld Wholesale|330"
        };

        private const decimal OpeningFunds = 3000000m;
        private const int FirstYear = 2023;

        private static decimal BusinessMoney()
        {
            decimal money = OpeningFunds;
            foreach (Sale sale in LoadSales()) { money = money + sale.Amount; }
            foreach (Purchase pu in LoadPurchases()) { money = money - pu.Total(); }
            int months = (DateTime.Today.Year - FirstYear) * 12 + DateTime.Today.Month;
            money = money - MonthlyPayroll() * months;
            return money;
        }

        private static bool CanAfford(decimal cost)
        {
            decimal money = BusinessMoney();
            if (cost <= money) { return true; }
            Console.WriteLine("\n  Not enough business money. Needed: PHP " + cost.ToString("N2") + ", available: PHP " + money.ToString("N2") + ".");
            Pause();
            return false;
        }

        private static void SeedCatalogs()
        {
            if (!Store.Exists("catalog_equipment.txt")) { Store.Write("catalog_equipment.txt", new List<string>(equipmentCatalog)); }
            if (!Store.Exists("catalog_products.txt")) { Store.Write("catalog_products.txt", new List<string>(productCatalog)); }
        }

        private static List<string[]> LoadEquipmentCatalog(string category)
        {
            List<string[]> rows = new List<string[]>();
            foreach (string line in Store.Read("catalog_equipment.txt"))
            {
                string[] f = line.Split('|');
                decimal p1;
                decimal p2;
                if (f.Length < 7 || f[0] != category) { continue; }
                if (!decimal.TryParse(f[4], NumberStyles.Number, Store.Inv, out p1)) { continue; }
                if (!decimal.TryParse(f[6], NumberStyles.Number, Store.Inv, out p2)) { continue; }
                rows.Add(f);
            }
            return rows;
        }

        private static List<string[]> LoadProductCatalog(string category, List<Product> products)
        {
            List<string[]> rows = new List<string[]>();
            foreach (string line in Store.Read("catalog_products.txt"))
            {
                string[] f = line.Split('|');
                decimal selling;
                decimal c1;
                decimal c2;
                int reorder;
                if (f.Length < 8 || f[0] != category) { continue; }
                if (!decimal.TryParse(f[2], NumberStyles.Number, Store.Inv, out selling)) { continue; }
                if (!int.TryParse(f[3], out reorder)) { continue; }
                if (!decimal.TryParse(f[5], NumberStyles.Number, Store.Inv, out c1)) { continue; }
                if (!decimal.TryParse(f[7], NumberStyles.Number, Store.Inv, out c2)) { continue; }
                bool exists = false;
                foreach (Product p in products) { if (p.Name.ToLower() == f[1].ToLower()) { exists = true; } }
                if (!exists) { rows.Add(f); }
            }
            return rows;
        }

        private static void AddProductOffers(string productName, List<string> suppliers, List<decimal> prices)
        {
            foreach (string line in Store.Read("catalog_products.txt"))
            {
                string[] f = line.Split('|');
                decimal c1;
                decimal c2;
                if (f.Length < 8 || f[1].ToLower() != productName.ToLower()) { continue; }
                if (!decimal.TryParse(f[5], NumberStyles.Number, Store.Inv, out c1)) { continue; }
                if (!decimal.TryParse(f[7], NumberStyles.Number, Store.Inv, out c2)) { continue; }
                if (!suppliers.Contains(f[4])) { suppliers.Add(f[4]); prices.Add(c1); }
                if (!suppliers.Contains(f[6])) { suppliers.Add(f[6]); prices.Add(c2); }
            }
        }

        private static void ChooseSupplier(List<string> suppliers, List<decimal> prices, out string supplier, out decimal price)
        {
            Console.WriteLine("\n  Choose the supplier (price of ONE piece):");
            for (int i = 0; i < suppliers.Count; i++)
            {
                Console.WriteLine("  " + (i + 1) + ". " + suppliers[i].PadRight(28) + ("PHP " + prices[i].ToString("N2")).PadLeft(16));
            }
            Console.WriteLine("  " + (suppliers.Count + 1) + ". Other supplier (type the name and the price)");
            int pick = ReadInt("Supplier: ", 1, suppliers.Count + 1);
            if (pick <= suppliers.Count)
            {
                supplier = suppliers[pick - 1];
                price = prices[pick - 1];
                return;
            }
            supplier = ReadString("Supplier name: ");
            price = (decimal)ReadDouble("Price of ONE piece in PHP: ");
        }

        private static string PickOrType(string title, List<string> options, string typePrompt)
        {
            Console.WriteLine("\n  " + title + ":");
            for (int i = 0; i < options.Count; i++) { Console.WriteLine("  " + (i + 1) + ". " + options[i]); }
            Console.WriteLine("  " + (options.Count + 1) + ". Other (type it)");
            int pick = ReadInt("Choose: ", 1, options.Count + 1);
            if (pick <= options.Count) { return options[pick - 1]; }
            return ReadString(typePrompt);
        }

        private static void BuyEquipment(List<Equipment> items)
        {
            Console.WriteLine("\n  Business money: PHP " + BusinessMoney().ToString("N2"));
            Console.WriteLine("\n  Category: 1. Diagnostic  2. Surgical  3. Laboratory  4. Ward  5. Grooming  6. Office");
            int c = ReadInt("Category (0 = go back): ", 0, 6);
            if (c == 0) { return; }
            string[] categories = { "", "Diagnostic", "Surgical", "Laboratory", "Ward", "Grooming", "Office" };

            string name = "";
            decimal unitCost = 0m;
            string supplier = "";
            string location = "";
            int pick = 0;

            List<string[]> catalog = LoadEquipmentCatalog(categories[c]);
            if (catalog.Count > 0)
            {
                Console.WriteLine("\n  " + categories[c] + " equipment you can buy:");
                for (int i = 0; i < catalog.Count; i++)
                {
                    string[] f = catalog[i];
                    decimal low = decimal.Parse(f[4], Store.Inv);
                    decimal other = decimal.Parse(f[6], Store.Inv);
                    if (other < low) { low = other; }
                    Console.WriteLine("  " + (i + 1).ToString().PadLeft(2) + ". " + f[1].PadRight(34) + ("from PHP " + low.ToString("N2")).PadLeft(20));
                }
                Console.WriteLine("  " + (catalog.Count + 1).ToString().PadLeft(2) + ". Other equipment (type the details myself)");
                pick = ReadInt("Equipment (0 = go back): ", 0, catalog.Count + 1);
                if (pick == 0) { return; }
            }

            if (pick >= 1 && pick <= catalog.Count)
            {
                string[] f = catalog[pick - 1];
                name = f[1];
                location = f[2];
                List<string> suppliers = new List<string>();
                List<decimal> prices = new List<decimal>();
                suppliers.Add(f[3]); prices.Add(decimal.Parse(f[4], Store.Inv));
                suppliers.Add(f[5]); prices.Add(decimal.Parse(f[6], Store.Inv));
                Console.WriteLine("\n  " + name);
                ChooseSupplier(suppliers, prices, out supplier, out unitCost);
            }
            else
            {
                Console.WriteLine("\n  Fill in the details of the new equipment:");
                name = ReadString("Equipment name (example: Blood Analyzer): ");
                unitCost = (decimal)ReadDouble("Price of ONE piece in PHP (example: 100000): ");
                supplier = ReadString("Supplier = the company or shop you bought it from (example: MedEquip Philippines): ");
                location = ReadString("Room where it will be kept (example: Laboratory): ");
            }

            int qty = ReadInt("How many pieces are you buying? (number): ", 1, 1000);
            decimal total = qty * unitCost;
            if (!CanAfford(total)) { return; }
            decimal before = BusinessMoney();
            Console.WriteLine("\n  Buy " + qty + " x " + name + " at PHP " + unitCost.ToString("N2") + " each = PHP " + total.ToString("N2"));
            Console.WriteLine("  Supplier: " + supplier + "   Room: " + location);
            Console.WriteLine("  Business money: PHP " + before.ToString("N2") + "  ->  PHP " + (before - total).ToString("N2"));
            if (!ReadYesNo("  Confirm the purchase? (y/n): ")) { return; }

            Equipment existing = null;
            foreach (Equipment e in items)
            {
                if (e.Name.ToLower() == name.ToLower() && e.UnitCost == unitCost) { existing = e; }
            }
            if (existing != null) { existing.Qty = existing.Qty + qty; }
            else { items.Add(new Equipment(NextEquipmentId(items), name, categories[c], qty, unitCost, DateTime.Today, "Good", location)); }
            SaveEquipment(items);

            List<Purchase> purchases = LoadPurchases();
            purchases.Add(new Purchase(DateTime.Today, "Equipment: " + name, qty, unitCost, supplier));
            SavePurchases(purchases);
            Log("Bought equipment " + qty + " x " + name + " for PHP " + total.ToString("N2") + " from " + supplier);
            Console.WriteLine("\n  Bought " + qty + " x " + name + " for PHP " + total.ToString("N2") + ". The money was taken from the business money.");
            Console.WriteLine("  Business money now: PHP " + BusinessMoney().ToString("N2"));
            Pause();
        }

        private static void RepairEquipment(List<Equipment> items)
        {
            Equipment e = PickEquipment(items, "\nEquipment ID that was repaired (0 = go back): ");
            if (e == null) { return; }
            if (e.Condition == "Good")
            {
                Console.WriteLine("  " + e.Name + " is already in good condition, so it does not need a repair.");
                Pause();
                return;
            }

            decimal rate = 0.10m;
            if (e.Condition == "Out of service") { rate = 0.30m; }
            decimal estimate = Math.Round(e.UnitCost * rate);
            Console.WriteLine("\n  Condition: " + e.Condition);
            Console.WriteLine("  Estimated repair cost: PHP " + estimate.ToString("N2") + " (" + (rate * 100m).ToString("0") + "% of the price of one piece)");
            decimal cost = estimate;
            if (!ReadYesNo("  Use this cost? (y = yes, n = type the real cost): ")) { cost = (decimal)ReadDouble("Real repair cost (PHP): "); }
            if (!CanAfford(cost)) { return; }
            List<string> shops = new List<string>();
            shops.Add("BioMed Repair Center");
            shops.Add("VetTech Service Center");
            shops.Add("MedEquip Repair Services");
            string shop = PickOrType("Who repaired it?", shops, "Repair shop name: ");

            e.Condition = "Good";
            SaveEquipment(items);

            List<Purchase> purchases = LoadPurchases();
            purchases.Add(new Purchase(DateTime.Today, "Repair: " + e.Name, 1, cost, shop));
            SavePurchases(purchases);
            Log("Repaired " + e.Name + " for PHP " + cost.ToString("N2") + " (" + shop + ")");
            Console.WriteLine("\n  Repair of " + e.Name + " saved (PHP " + cost.ToString("N2") + "). It is now Good.");
            Pause();
        }

        private static void ChangeCondition(List<Equipment> items)
        {
            Equipment e = PickEquipment(items, "\nEquipment ID (0 = go back): ");
            if (e == null) { return; }
            Console.WriteLine("  1. Good   2. Needs repair   3. Out of service");
            string[] conditions = { "", "Good", "Needs repair", "Out of service" };
            e.Condition = conditions[ReadInt("New condition: ", 1, 3)];
            SaveEquipment(items);
            Log("Changed the condition of " + e.Name + " to " + e.Condition);
            Console.WriteLine("  Saved.");
            Pause();
        }

        private static void MoveEquipment(List<Equipment> items)
        {
            Equipment e = PickEquipment(items, "\nEquipment ID (0 = go back): ");
            if (e == null) { return; }
            e.Location = ReadString("New room: ");
            SaveEquipment(items);
            Console.WriteLine("  Saved.");
            Pause();
        }

        private static void RemoveEquipment(List<Equipment> items)
        {
            Equipment e = PickEquipment(items, "\nEquipment ID to remove (0 = go back): ");
            if (e == null) { return; }
            if (ReadYesNo("  Remove " + e.Name + "? (y/n): "))
            {
                items.Remove(e);
                SaveEquipment(items);
                Log("Removed equipment " + e.Name);
                Console.WriteLine("  Removed.");
            }
            Pause();
        }

        private static void ShopMenu(string owner)
        {
            while (true)
            {
                Header("SHOP - PET PRODUCTS");
                List<Product> products = LoadProducts();
                List<string[]> rows = new List<string[]>();
                List<Product> forSale = new List<Product>();
                foreach (Product p in products)
                {
                    if (p.ForCounter() && p.Stock > 0)
                    {
                        forSale.Add(p);
                        rows.Add(new string[] { p.Id.ToString(), p.Name, p.Category, p.Price.ToString("N2"), p.Stock.ToString() });
                    }
                }
                PrintTable(new string[] { "ID", "Product", "Category", "Price (PHP)", "In stock" }, rows, new int[] { 0, 3, 4 });
                if (forSale.Count == 0)
                {
                    Pause();
                    return;
                }

                int id = ReadInt("\nProduct ID to buy (0 = go back): ", 0, 9999);
                if (id == 0) { return; }
                Product chosen = FindProduct(forSale, id);
                if (chosen == null)
                {
                    Console.WriteLine("  That product is not for sale.");
                    Pause();
                    continue;
                }
                int qty = ReadInt("Quantity (1-" + chosen.Stock + "): ", 1, chosen.Stock);
                decimal total = chosen.Price * qty;
                if (!ReadYesNo("  Total is PHP " + total.ToString("N2") + ". Buy? (y/n): ")) { continue; }

                decimal paid;
                string method = TakePayment(total, out paid);
                chosen.Stock = chosen.Stock - qty;
                SaveProducts(products);

                List<Sale> sales = LoadSales();
                sales.Add(new Sale(DateTime.Today, "Shop: " + chosen.Name + " x" + qty + " (" + owner + ") [" + method + "]", total));
                SaveSales(sales);
                Log("Shop sale: " + qty + " x " + chosen.Name + " for PHP " + total.ToString("N2") + " (" + method + ") to " + owner);

                string receipt = ShopReceipt(owner, chosen, qty, total, method, paid);
                List<string> receiptLines = new List<string>();
                receiptLines.Add(receipt);
                Store.Write("receipts/shop_" + DateTime.Now.ToString("yyyyMMdd_HHmmss", Store.Inv) + ".txt", receiptLines);
                Console.WriteLine("\n" + receipt);
                Pause();
            }
        }

        private static string ShopReceipt(string owner, Product p, int qty, decimal total, string method, decimal paid)
        {
            string bar = new string('=', 44);
            List<string> r = new List<string>();
            r.Add(bar);
            r.Add("        VETERINARY CLINIC - SHOP RECEIPT");
            r.Add(bar);
            r.Add("Date     : " + Store.DateAndTime(DateTime.Now));
            r.Add("Customer : " + owner);
            r.Add("Item     : " + p.Name);
            r.Add("Price    : PHP " + p.Price.ToString("N2") + " x " + qty);
            r.Add(new string('-', 44));
            r.Add("TOTAL    : PHP " + total.ToString("N2"));
            r.Add("Paid     : PHP " + paid.ToString("N2") + " (" + method + ")");
            r.Add("Change   : PHP " + (paid - total).ToString("N2"));
            r.Add("               *** PAID ***");
            r.Add(bar);
            r.Add("        Thank you for shopping with us!");
            return string.Join(Environment.NewLine, r);
        }

        private static List<Sale> LoadSales()
        {
            List<Sale> sales = new List<Sale>();
            foreach (string line in Store.Read("sales.txt"))
            {
                try
                {
                    string[] f = line.Split('|');
                    sales.Add(new Sale(DateTime.ParseExact(f[0], "yyyy-MM-dd", Store.Inv), f[1], decimal.Parse(f[2], Store.Inv)));
                }
                catch (Exception) { Console.WriteLine("  Skipped bad line in sales.txt (fix it in the file): " + line); }
            }
            return sales;
        }

        private static void SaveSales(List<Sale> sales)
        {
            List<string> lines = new List<string>();
            foreach (Sale s in sales)
            {
                lines.Add(s.Date.ToString("yyyy-MM-dd", Store.Inv) + "|" + s.Description + "|" + s.Amount.ToString("F2", Store.Inv));
            }
            Store.Write("sales.txt", lines);
        }

        private static void RecordSale(Appointment a)
        {
            List<Sale> sales = LoadSales();
            sales.Add(new Sale(DateTime.Today, "Receipt #" + a.Id + " - " + a.Pet.Name + " (" + a.ServiceName() + ") [" + a.PaymentMethod + "]", a.CalculateTotal()));
            SaveSales(sales);
        }

        private static void SeedSales()
        {
            List<Sale> sales = new List<Sale>();
            double[] season = { 0.95, 0.90, 1.00, 1.05, 1.10, 1.00, 0.95, 0.95, 1.00, 1.05, 1.10, 1.20 };
            double[] growth = { 1.00, 1.08, 1.16, 1.25 };
            Random rnd = new Random(2026);
            for (int year = 2023; year <= 2026; year++)
            {
                for (int month = 1; month <= 12; month++)
                {
                    int daysInMonth = DateTime.DaysInMonth(year, month);
                    decimal monthLuck = rnd.Next(90, 113) / 100m;
                    for (int d = 1; d <= daysInMonth; d++)
                    {
                        DateTime day = new DateTime(year, month, d);
                        if (day > DateTime.Today) { continue; }
                        if (day.DayOfWeek == DayOfWeek.Sunday) { continue; }

                        decimal factor = (decimal)(season[month - 1] * growth[year - 2023]) * monthLuck;
                        if (day.DayOfWeek == DayOfWeek.Saturday) { factor = factor * 1.25m; }
                        decimal appointments = Math.Round(15000m * factor * rnd.Next(90, 111) / 100m / 10m) * 10m;
                        decimal shop = Math.Round(4500m * factor * rnd.Next(85, 116) / 100m / 10m) * 10m;
                        sales.Add(new Sale(day, "Appointments of the day (sample)", appointments));
                        sales.Add(new Sale(day, "Shop sales of the day (sample)", shop));
                    }
                }
            }

            string[] extraDates = { "2026-01-08", "2026-01-22", "2026-02-03", "2026-02-17", "2026-03-06", "2026-03-19", "2026-03-28", "2026-04-09", "2026-04-23", "2026-05-07",
                                    "2026-05-21", "2026-06-04", "2026-06-18", "2026-07-02", "2026-07-16", "2026-08-12", "2026-09-09", "2026-09-24", "2026-10-14", "2026-11-11" };
            string[] extraNames = { "Consultation", "Grooming (Bathing)", "Vaccination", "Surgery (Neuter)", "Checkup", "Grooming (Nails, Haircut)", "Consultation", "Vaccination", "Surgery (Spay)", "Checkup",
                                    "Grooming (Haircut)", "Consultation", "Vaccination", "Grooming (Nails, Bathing)", "Surgery (Neuter)", "Checkup", "Consultation", "Grooming (Haircut, Bathing)", "Vaccination", "Surgery (Spay)" };
            decimal[] extraAmounts = { 500m, 150m, 400m, 2500m, 350m, 300m, 500m, 400m, 3500m, 350m,
                                       200m, 500m, 400m, 250m, 2500m, 350m, 500m, 350m, 400m, 3500m };
            for (int i = 0; i < extraDates.Length; i++)
            {
                DateTime day = DateTime.ParseExact(extraDates[i], "yyyy-MM-dd", Store.Inv);
                if (day > DateTime.Today) { continue; }
                sales.Add(new Sale(day, extraNames[i] + " (sample)", extraAmounts[i]));
            }
            SaveSales(sales);
        }

        private static void ShowSales(List<Sale> sales, string title, DateTime first, DateTime last, bool perSale)
        {
            Header(title);
            decimal total = 0m;
            List<string[]> rows = new List<string[]>();
            List<string> labels = new List<string>();
            List<double> values = new List<double>();
            foreach (Sale s in sales)
            {
                if (s.Date >= first && s.Date < last)
                {
                    rows.Add(new string[] { s.Date.ToString("yyyy-MM-dd"), s.Description, s.Amount.ToString("N2") });
                    total = total + s.Amount;

                    string label = s.Date.ToString("MM-dd");
                    if (perSale) { label = Cut(s.Description, 30); }
                    int index = labels.IndexOf(label);
                    if (index < 0)
                    {
                        labels.Add(label);
                        values.Add((double)s.Amount);
                    }
                    else { values[index] = values[index] + (double)s.Amount; }
                }
            }
            PrintTable(new string[] { "Date", "Description", "Amount (PHP)" }, rows, new int[] { 2 });
            Console.WriteLine("\n  Number of sales: " + rows.Count);
            Console.WriteLine("  TOTAL SALES: PHP " + total.ToString("N2"));
            ShowBarChart("Sales (PHP)", labels, values);
            Pause();
        }

        private static void ShowYearSales(List<Sale> sales, int year)
        {
            Header("YEARLY SALES REPORT - " + year);
            List<string[]> rows = new List<string[]>();
            decimal yearTotal = 0m;
            int yearCount = 0;
            List<string> labels = new List<string>();
            List<double> values = new List<double>();
            for (int month = 1; month <= 12; month++)
            {
                decimal total = 0m;
                int count = 0;
                foreach (Sale s in sales)
                {
                    if (s.Date.Year == year && s.Date.Month == month)
                    {
                        total = total + s.Amount;
                        count++;
                    }
                }
                string monthName = new DateTime(year, month, 1).ToString("MMMM", Store.Inv);
                rows.Add(new string[] { monthName, count.ToString(), total.ToString("N2") });
                labels.Add(monthName);
                values.Add((double)total);
                yearTotal = yearTotal + total;
                yearCount = yearCount + count;
            }
            rows.Add(new string[] { "TOTAL", yearCount.ToString(), yearTotal.ToString("N2") });
            PrintTable(new string[] { "Month", "Sales", "Total (PHP)" }, rows, new int[] { 1, 2 });
            ShowBarChart("Total sales per month " + year + " (PHP)", labels, values);
            Pause();
        }

        private static int PickSale(List<Sale> sales)
        {
            DateTime day = ReadDate("Date of the sale (yyyy-MM-dd): ", "yyyy-MM-dd");
            List<string[]> rows = new List<string[]>();
            for (int i = 0; i < sales.Count; i++)
            {
                if (sales[i].Date == day) { rows.Add(new string[] { (i + 1).ToString(), sales[i].Description, sales[i].Amount.ToString("N2") }); }
            }
            if (rows.Count == 0)
            {
                Console.WriteLine("  No sales on that date.");
                return -1;
            }
            PrintTable(new string[] { "No.", "Description", "Amount (PHP)" }, rows, new int[] { 0, 2 });
            return ReadInt("Sale number (0 = go back): ", 0, sales.Count) - 1;
        }

        private static void SalesMenu()
        {
            while (true)
            {
                Header("SALES REPORTS");
                List<Sale> sales = LoadSales();
                Console.WriteLine("\n  1. Daily report");
                Console.WriteLine("  2. Monthly report");
                Console.WriteLine("  3. Yearly report (2023-2026)");
                Console.WriteLine("  4. Add sale");
                Console.WriteLine("  5. Edit sale amount");
                Console.WriteLine("  6. Delete sale");
                Console.WriteLine("  0. Back");

                int choice = ReadInt("\nChoose: ", 0, 6);
                if (choice == 0) { return; }

                if (choice == 1)
                {
                    DateTime day = ReadDate("Date (yyyy-MM-dd): ", "yyyy-MM-dd");
                    ShowSales(sales, "DAILY SALES REPORT - " + day.ToString("yyyy-MM-dd"), day, day.AddDays(1), true);
                }
                else if (choice == 2)
                {
                    int year = ReadInt("Year: ", 2000, 2100);
                    int month = ReadInt("Month (1-12): ", 1, 12);
                    DateTime first = new DateTime(year, month, 1);
                    ShowSales(sales, "MONTHLY SALES REPORT - " + first.ToString("yyyy-MM"), first, first.AddMonths(1), false);
                }
                else if (choice == 3)
                {
                    int year = ReadInt("Year (2023-2026): ", 2023, 2026);
                    ShowYearSales(sales, year);
                }
                else if (choice == 4)
                {
                    sales.Add(new Sale(ReadDate("Date (yyyy-MM-dd): ", "yyyy-MM-dd"), ReadString("Description: "), (decimal)ReadDouble("Amount: ")));
                    SaveSales(sales);
                    Console.WriteLine("  Sale added.");
                    Pause();
                }
                else
                {
                    int n = PickSale(sales);
                    if (n >= 0)
                    {
                        if (choice == 5) { sales[n].Amount = (decimal)ReadDouble("New amount: "); }
                        else { sales.RemoveAt(n); }
                        SaveSales(sales);
                        Console.WriteLine("  Done.");
                    }
                    Pause();
                }
            }
        }

        private static string Cut(string text, int max)
        {
            if (text.Length <= max) { return text; }
            return text.Substring(0, max - 3) + "...";
        }

        private static void PrintTable(string[] headers, List<string[]> rows, int[] rightCols)
        {
            if (rows.Count == 0)
            {
                Console.WriteLine("  None.");
                return;
            }

            Table table = new Table();
            table.Border = TableBorder.Rounded;

            for (int c = 0; c < headers.Length; c++)
            {
                TableColumn column = new TableColumn(headers[c]);
                if (Array.IndexOf(rightCols, c) >= 0) { column.Alignment = Justify.Right; }
                table.AddColumn(column);
            }

            foreach (string[] row in rows)
            {
                string[] cells = new string[row.Length];
                for (int c = 0; c < row.Length; c++)
                {
                    cells[c] = Markup.Escape(Cut(row[c], 38));
                }
                table.AddRow(cells);
            }

            AnsiConsole.Write(table);
        }

        private static void ShowBarChart(string title, List<string> labels, List<double> values)
        {
            if (labels.Count == 0) { return; }

            BarChart chart = new BarChart();
            chart.Width = 70;
            chart.Label = "[bold]" + title + "[/]";
            for (int i = 0; i < labels.Count; i++)
            {
                string label = labels[i].Replace("[", "(").Replace("]", ")");
                chart.AddItem(label, values[i], Color.Green);
            }

            Console.WriteLine();
            AnsiConsole.Write(chart);
        }

        private static bool DoctorTreats(Veterinarian v, string petKind)
        {
            if (petKind == "") { return true; }
            if (petKind == "Exotic") { return v.Specialty == ExoticSpecialty; }
            return v.Specialty != ExoticSpecialty;
        }

        private static void ShowVets(string surgery, string petKind)
        {
            List<string[]> rows = new List<string[]>();
            foreach (Veterinarian v in clinic.Vets)
            {
                if ((surgery == "" || v.CanDo(surgery)) && DoctorTreats(v, petKind))
                {
                    rows.Add(new string[] { v.Id.ToString(), "Dr. " + v.Name, v.Specialty, v.SurgerySkill, v.License, v.Contact });
                }
            }
            PrintTable(new string[] { "ID", "Doctor", "Specialty", "Surgery", "License", "Contact" }, rows, new int[] { 0 });
        }

        private static void ShowPatients(List<Patient> patients)
        {
            List<string[]> rows = new List<string[]>();
            foreach (Patient p in patients)
            {
                string vaccines = "none";
                if (p.Vaccinations.Count > 0) { vaccines = Cut(string.Join(", ", p.Vaccinations), 34); }
                rows.Add(new string[] { p.Id.ToString(), p.Name, p.GetSpecies(), p.Age.ToString(), p.Owner, p.Contact, vaccines });
            }
            PrintTable(new string[] { "ID", "Pet", "Species", "Age", "Owner", "Contact", "Vaccinations" }, rows, new int[] { 0, 3 });
        }

        private static void ShowAppointments(List<Appointment> list)
        {
            List<string[]> rows = new List<string[]>();
            foreach (Appointment a in list)
            {
                rows.Add(new string[] { a.Id.ToString(), a.Start.ToString("yyyy-MM-dd"),
                                        Store.Time(a.Start) + " - " + Store.Time(a.GetEnd()),
                                        a.Pet.Name, a.Pet.Owner, a.ProviderName(), a.ServiceName(), a.StatusText() });
            }
            PrintTable(new string[] { "ID", "Date", "Time", "Pet", "Owner", "Doctor/Groomer", "Service", "Status" }, rows, new int[] { 0 });
        }

        private static string ReadPassword(string prompt)
        {
            Console.Write(prompt);
            string pw = "";
            while (true)
            {
                ConsoleKeyInfo key = Console.ReadKey(true);
                if (key.Key == ConsoleKey.Enter)
                {
                    Console.WriteLine();
                    return pw;
                }
                if (key.Key == ConsoleKey.Backspace)
                {
                    if (pw.Length > 0)
                    {
                        pw = pw.Substring(0, pw.Length - 1);
                        Console.Write("\b \b");
                    }
                }
                else if (key.KeyChar != '\0')
                {
                    pw = pw + key.KeyChar;
                    Console.Write("*");
                }
            }
        }

        private static bool CheckPassword(string correct, string label, string who)
        {
            currentUser = who;
            for (int tries = 1; tries <= 3; tries++)
            {
                if (ReadPassword(label) == correct)
                {
                    Log("Logged in");
                    return true;
                }
                Console.WriteLine("  Wrong password. " + (3 - tries) + " attempt(s) left.");
            }
            Log("FAILED login (3 wrong attempts)");
            currentUser = "";
            Pause();
            return false;
        }

        private static string currentUser = "";

        private static void Log(string action)
        {
            try
            {
                string who = currentUser;
                if (who == "") { who = "-"; }
                string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", Store.Inv) + "|" + who + "|" + action.Replace("|", "/");
                File.AppendAllText(Path.Combine(Store.Dir, "log.txt"), line + Environment.NewLine);
            }
            catch (Exception) { }
        }

        private static void ShowLog()
        {
            Header("ACTIVITY LOG - WHO DID WHAT");
            List<string> lines = Store.Read("log.txt");
            if (lines.Count == 0)
            {
                Console.WriteLine("\n  Nothing has been logged yet.");
                Pause();
                return;
            }
            int first = 0;
            if (lines.Count > 30) { first = lines.Count - 30; }
            List<string[]> rows = new List<string[]>();
            for (int i = first; i < lines.Count; i++)
            {
                string[] f = lines[i].Split('|');
                if (f.Length >= 3) { rows.Add(new string[] { f[0], f[1], Cut(f[2], 80) }); }
            }
            Console.WriteLine("\n  Showing the last " + rows.Count + " of " + lines.Count + " entries (newest at the bottom).");
            Console.WriteLine("  The whole log is in: " + Path.Combine(Store.Dir, "log.txt"));
            PrintTable(new string[] { "Date and time", "Who", "What happened" }, rows, new int[0]);
            Pause();
        }

        private static void Header(string title)
        {
            Console.Clear();
            Console.WriteLine(new string('=', 60));
            Console.WriteLine("  " + title);
            Console.WriteLine(new string('=', 60));
        }

        private static void Pause()
        {
            Console.Write("\nPress Enter to continue...");
            Console.ReadLine();
        }

        private static string Input(string prompt)
        {
            Console.Write(prompt);
            string s = Console.ReadLine();
            if (s == null) { s = ""; }
            return s.Trim();
        }

        private static string ReadString(string prompt)
        {
            while (true)
            {
                string s = Input(prompt).Replace("|", "/").Replace(";", ",");
                if (s != "") { return s; }
                Console.WriteLine("  Input cannot be empty.");
            }
        }

        private static int ReadInt(string prompt, int min, int max)
        {
            while (true)
            {
                int n;
                if (int.TryParse(Input(prompt), out n) && n >= min && n <= max) { return n; }
                Console.WriteLine("  Enter a number from " + min + " to " + max + ".");
            }
        }

        private static double ReadDouble(string prompt)
        {
            while (true)
            {
                double d;
                if (double.TryParse(Input(prompt), NumberStyles.Float, Store.Inv, out d) && d > 0) { return d; }
                Console.WriteLine("  Please enter a positive number.");
            }
        }

        private static bool ReadYesNo(string prompt)
        {
            while (true)
            {
                string s = Input(prompt).ToLower();
                if (s == "y" || s == "yes") { return true; }
                if (s == "n" || s == "no") { return false; }
                Console.WriteLine("  Please answer y or n.");
            }
        }

        private static DateTime ReadTime(string prompt)
        {
            string[] formats = { "h:mm tt", "h:mmtt" };
            while (true)
            {
                DateTime t;
                if (DateTime.TryParseExact(Input(prompt).ToUpper(), formats, Store.Inv, DateTimeStyles.None, out t)) { return t; }
                Console.WriteLine("  Use the format h:mm AM or PM, for example 9:30 AM or 2:15 PM.");
            }
        }

        private static DateTime ReadDate(string prompt, string format)
        {
            while (true)
            {
                DateTime d;
                if (DateTime.TryParseExact(Input(prompt), format, Store.Inv, DateTimeStyles.None, out d)) { return d; }
                Console.WriteLine("  Use the format " + format + ".");
            }
        }
    }
}