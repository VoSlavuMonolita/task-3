using System;
using System.Collections.Generic;
using System.Linq;

namespace EmployeeManagementSystem
{
    // Перечисление должностей
    public enum Position
    {
        GeneralDirector,
        DepartmentDirector,
        DepartmentHead,
        Employee
    }

    // Класс сотрудника
    public class Employee
    {
        public int Id { get; set; }
        public string FullName { get; set; }
        public DateTime HireDate { get; set; }
        public List<EmployeePosition> Positions { get; set; } = new List<EmployeePosition>();
        public Employee Manager { get; set; }

        public override string ToString()
        {
            return $"{FullName} (ID: {Id})";
        }
    }

    // Класс для связи сотрудника с должностью (для учета совмещения)
    public class EmployeePosition
    {
        public Position Position { get; set; }
        public decimal Salary { get; set; }
        public decimal Rate { get; set; } // от 0 до 1 (ставка)
        public string Department { get; set; }

        public override string ToString()
        {
            return $"{Position} в {Department} ({Rate * 100}%, {Salary:C})";
        }
    }

    // Класс штатного расписания
    public class StaffingSchedule
    {
        public class StaffingPosition
        {
            public Position Position { get; set; }
            public string Department { get; set; }
            public int RequiredCount { get; set; } // требуемое количество ставок
            public decimal BaseSalary { get; set; }
            public decimal CurrentCount { get; set; } // изменено с int на decimal
        }

        private List<StaffingPosition> _positions = new List<StaffingPosition>();

        // Добавить позицию в штатное расписание
        public void AddPosition(Position position, string department, int requiredCount, decimal baseSalary)
        {
            _positions.Add(new StaffingPosition
            {
                Position = position,
                Department = department,
                RequiredCount = requiredCount,
                BaseSalary = baseSalary,
                CurrentCount = 0
            });
        }

        // Проверить возможность занятия должности
        public bool CanOccupyPosition(Position position, string department, decimal rate)
        {
            var staffingPos = _positions
                .FirstOrDefault(p => p.Position == position && p.Department == department);

            if (staffingPos == null)
                return false;

            // Исправлено: сравниваем decimal с int через явное преобразование
            return (staffingPos.CurrentCount + rate) <= staffingPos.RequiredCount;
        }

        // Занять ставку
        public void OccupyPosition(Position position, string department, decimal rate)
        {
            var staffingPos = _positions
                .FirstOrDefault(p => p.Position == position && p.Department == department);

            if (staffingPos != null)
            {
                staffingPos.CurrentCount += rate;
            }
        }

        // Освободить ставку
        public void ReleasePosition(Position position, string department, decimal rate)
        {
            var staffingPos = _positions
                .FirstOrDefault(p => p.Position == position && p.Department == department);

            if (staffingPos != null)
            {
                staffingPos.CurrentCount -= rate;
            }
        }

        // Получить базовый оклад для должности
        public decimal GetBaseSalary(Position position, string department)
        {
            return _positions
                .FirstOrDefault(p => p.Position == position && p.Department == department)?
                .BaseSalary ?? 0;
        }

        // Вывести штатное расписание
        public void PrintSchedule()
        {
            Console.WriteLine("\n=== ШТАТНОЕ РАСПИСАНИЕ ===");
            foreach (var pos in _positions)
            {
                Console.WriteLine($"{pos.Position} в {pos.Department}: {pos.CurrentCount}/{pos.RequiredCount} ставок, Оклад: {pos.BaseSalary:C}");
            }
        }
    }

    // Класс отдела кадров
    public class HRDepartment
    {
        private List<Employee> _employees = new List<Employee>();
        private StaffingSchedule _schedule;
        private int _nextId = 1;

        public Employee GeneralDirector { get; private set; }

        public HRDepartment(StaffingSchedule schedule)
        {
            _schedule = schedule;
            InitializeOrganization();
        }

        // Инициализация организации (создание гендиректора)
        private void InitializeOrganization()
        {
            // Сначала добавляем позицию гендиректора в штатное расписание
            _schedule.AddPosition(Position.GeneralDirector, "Управление", 1, 300000);

            // Создаем генерального директора
            GeneralDirector = new Employee
            {
                Id = _nextId++,
                FullName = "Иванов Иван Иванович",
                HireDate = DateTime.Now,
                Manager = null
            };

            var directorPosition = new EmployeePosition
            {
                Position = Position.GeneralDirector,
                Salary = _schedule.GetBaseSalary(Position.GeneralDirector, "Управление"),
                Rate = 1.0m,
                Department = "Управление"
            };

            GeneralDirector.Positions.Add(directorPosition);
            _schedule.OccupyPosition(Position.GeneralDirector, "Управление", 1.0m);
            _employees.Add(GeneralDirector);

            Console.WriteLine($"Создана организация. Генеральный директор: {GeneralDirector.FullName}");
        }

        // Принятие на работу
        public bool HireEmployee(string fullName, Position position, string department, decimal rate, Employee manager)
        {
            // Проверяем штатное расписание
            if (!_schedule.CanOccupyPosition(position, department, rate))
            {
                Console.WriteLine($"Невозможно принять сотрудника: нет свободных ставок для {position} в {department}");
                return false;
            }

            // Создаем нового сотрудника
            var newEmployee = new Employee
            {
                Id = _nextId++,
                FullName = fullName,
                HireDate = DateTime.Now,
                Manager = manager
            };

            // Добавляем должность
            var employeePosition = new EmployeePosition
            {
                Position = position,
                Salary = _schedule.GetBaseSalary(position, department),
                Rate = rate,
                Department = department
            };

            newEmployee.Positions.Add(employeePosition);

            // Занимаем ставку в штатном расписании
            _schedule.OccupyPosition(position, department, rate);

            _employees.Add(newEmployee);

            Console.WriteLine($"Сотрудник {newEmployee.FullName} принят на работу как {position} в {department} ({rate * 100}%)");
            return true;
        }

        // Увольнение сотрудника
        public bool DismissEmployee(int employeeId)
        {
            var employee = _employees.FirstOrDefault(e => e.Id == employeeId);
            if (employee == null || employee == GeneralDirector)
            {
                Console.WriteLine("Невозможно уволить данного сотрудника");
                return false;
            }

            // Освобождаем все ставки сотрудника
            foreach (var pos in employee.Positions)
            {
                _schedule.ReleasePosition(pos.Position, pos.Department, pos.Rate);
            }

            _employees.Remove(employee);
            Console.WriteLine($"Сотрудник {employee.FullName} уволен");
            return true;
        }

        // Движение внутри организации (перевод на другую должность/отдел)
        public bool TransferEmployee(int employeeId, Position newPosition, string newDepartment, decimal newRate, Employee newManager)
        {
            var employee = _employees.FirstOrDefault(e => e.Id == employeeId);
            if (employee == null)
                return false;

            // Проверяем новую позицию в штатном расписании
            if (!_schedule.CanOccupyPosition(newPosition, newDepartment, newRate))
            {
                Console.WriteLine($"Невозможно перевести сотрудника: нет свободных ставок для {newPosition} в {newDepartment}");
                return false;
            }

            // Освобождаем старые позиции
            foreach (var oldPos in employee.Positions.ToList())
            {
                _schedule.ReleasePosition(oldPos.Position, oldPos.Department, oldPos.Rate);
            }

            // Очищаем старые должности и добавляем новую
            employee.Positions.Clear();

            var newEmployeePosition = new EmployeePosition
            {
                Position = newPosition,
                Salary = _schedule.GetBaseSalary(newPosition, newDepartment),
                Rate = newRate,
                Department = newDepartment
            };

            employee.Positions.Add(newEmployeePosition);
            employee.Manager = newManager;

            // Занимаем новую ставку
            _schedule.OccupyPosition(newPosition, newDepartment, newRate);

            Console.WriteLine($"Сотрудник {employee.FullName} переведен на должность {newPosition} в {newDepartment}");
            return true;
        }

        // Совмещение должностей
        public bool AddPositionToEmployee(int employeeId, Position additionalPosition, string department, decimal rate)
        {
            var employee = _employees.FirstOrDefault(e => e.Id == employeeId);
            if (employee == null)
                return false;

            // Проверяем, не занимает ли уже сотрудник эту должность
            if (employee.Positions.Any(p => p.Position == additionalPosition && p.Department == department))
            {
                Console.WriteLine("Сотрудник уже занимает эту должность");
                return false;
            }

            // Проверяем штатное расписание
            if (!_schedule.CanOccupyPosition(additionalPosition, department, rate))
            {
                Console.WriteLine($"Невозможно добавить совмещение: нет свободных ставок для {additionalPosition} в {department}");
                return false;
            }

            // Добавляем новую должность
            var newPosition = new EmployeePosition
            {
                Position = additionalPosition,
                Salary = _schedule.GetBaseSalary(additionalPosition, department),
                Rate = rate,
                Department = department
            };

            employee.Positions.Add(newPosition);

            // Занимаем ставку
            _schedule.OccupyPosition(additionalPosition, department, rate);

            Console.WriteLine($"Сотруднику {employee.FullName} добавлено совмещение: {additionalPosition} в {department} ({rate * 100}%)");
            return true;
        }

        // Вывод информации о всех сотрудниках
        public void PrintAllEmployees()
        {
            Console.WriteLine("\n=== СПИСОК СОТРУДНИКОВ ===");
            foreach (var emp in _employees)
            {
                Console.WriteLine($"\n{emp.FullName} (ID: {emp.Id})");
                Console.WriteLine($"  Дата приема: {emp.HireDate:dd.MM.yyyy}");
                Console.WriteLine($"  Руководитель: {emp.Manager?.FullName ?? "Нет"}");
                Console.WriteLine($"  Должности:");
                foreach (var pos in emp.Positions)
                {
                    Console.WriteLine($"    - {pos}");
                }
            }
        }

        // Поиск сотрудника по ID
        public Employee GetEmployeeById(int id)
        {
            return _employees.FirstOrDefault(e => e.Id == id);
        }
    }

    class Program
    {
        static void Main(string[] args)
        {
            // Инициализация штатного расписания
            var schedule = new StaffingSchedule();

            // Добавляем позиции в штатное расписание
            schedule.AddPosition(Position.DepartmentDirector, "IT", 1, 200000);
            schedule.AddPosition(Position.DepartmentDirector, "Финансы", 1, 180000);
            schedule.AddPosition(Position.DepartmentHead, "IT", 2, 150000);
            schedule.AddPosition(Position.DepartmentHead, "Финансы", 1, 130000);
            schedule.AddPosition(Position.Employee, "IT", 10, 80000);
            schedule.AddPosition(Position.Employee, "Финансы", 5, 70000);
            schedule.AddPosition(Position.Employee, "HR", 3, 75000);

            // Создаем отдел кадров
            var hr = new HRDepartment(schedule);

            // Выводим начальное состояние
            schedule.PrintSchedule();
            hr.PrintAllEmployees();

            Console.WriteLine("\n--- Пример работы отдела кадров ---\n");

            // Принимаем на работу директора по IT
            hr.HireEmployee("Петров Петр Петрович", Position.DepartmentDirector, "IT", 1.0m, hr.GeneralDirector);

            // Принимаем на работу начальника отдела в IT
            var itDirector = hr.GetEmployeeById(2);
            if (itDirector != null)
            {
                hr.HireEmployee("Сидорова Анна Владимировна", Position.DepartmentHead, "IT", 1.0m, itDirector);
            }

            // Принимаем на работу сотрудника в IT
            var itHead = hr.GetEmployeeById(3);
            if (itHead != null)
            {
                hr.HireEmployee("Козлов Алексей Сергеевич", Position.Employee, "IT", 1.0m, itHead);
            }

            // Принимаем на работу сотрудника в IT на 0.5 ставки
            if (itHead != null)
            {
                hr.HireEmployee("Михайлова Ольга Дмитриевна", Position.Employee, "IT", 0.5m, itHead);
            }

            // Добавляем совмещение сотруднику
            hr.AddPositionToEmployee(4, Position.Employee, "HR", 0.5m);

            // Выводим текущее состояние
            schedule.PrintSchedule();
            hr.PrintAllEmployees();

            // Пример перевода сотрудника
            Console.WriteLine("\n--- Перевод сотрудника ---");
            hr.TransferEmployee(4, Position.DepartmentHead, "Финансы", 1.0m, hr.GeneralDirector);

            // Пример увольнения
            Console.WriteLine("\n--- Увольнение сотрудника ---");
            hr.DismissEmployee(3);

            // Финальное состояние
            schedule.PrintSchedule();
            hr.PrintAllEmployees();

            Console.WriteLine("\nНажмите любую клавишу для выхода...");
            Console.ReadKey();
        }
    }
}