namespace FinanceApp.API.Services
{
    public interface ISlavicNameGenerator
    {
        string GenerateFullName();
        string GenerateFirstName();
        string GenerateLastName();
        string GeneratePatronymic();
    }

    public class SlavicNameGenerator : ISlavicNameGenerator
    {
        private static readonly string[] MaleFirstNames = 
        {
            "Александр", "Алексей", "Андрей", "Артём", "Борис",
            "Вадим", "Валентин", "Валерий", "Василий", "Виктор",
            "Владимир", "Владислав", "Геннадий", "Георгий", "Григорий",
            "Даниил", "Денис", "Дмитрий", "Евгений", "Иван",
            "Игорь", "Константин", "Лев", "Леонид", "Максим",
            "Михаил", "Никита", "Николай", "Олег", "Павел",
            "Пётр", "Роман", "Сергей", "Станислав", "Степан",
            "Тимофей", "Фёдор", "Юрий", "Ярослав"
        };

        private static readonly string[] FemaleFirstNames = 
        {
            "Александра", "Алина", "Анастасия", "Анна", "Валентина",
            "Валерия", "Варвара", "Вера", "Виктория", "Галина",
            "Дарья", "Евгения", "Екатерина", "Елена", "Ирина",
            "Ксения", "Лариса", "Любовь", "Людмила", "Марина",
            "Мария", "Надежда", "Наталья", "Оксана", "Ольга",
            "Полина", "Светлана", "София", "Татьяна", "Юлия"
        };

        private static readonly string[] LastNames = 
        {
            "Иванов", "Смирнов", "Кузнецов", "Попов", "Васильев",
            "Петров", "Соколов", "Михайлов", "Новиков", "Фёдоров",
            "Морозов", "Волков", "Алексеев", "Лебедев", "Семёнов",
            "Егоров", "Павлов", "Козлов", "Степанов", "Николаев",
            "Орлов", "Андреев", "Макаров", "Никитин", "Захаров"
        };

        private static readonly string[] MalePatronymics = 
        {
            "Александрович", "Алексеевич", "Анатольевич", "Андреевич", "Борисович",
            "Вадимович", "Валентинович", "Валерьевич", "Васильевич", "Викторович",
            "Владимирович", "Владиславович", "Геннадьевич", "Георгиевич", "Григорьевич",
            "Данилович", "Денисович", "Дмитриевич", "Евгеньевич", "Иванович"
        };

        private static readonly string[] FemalePatronymics = 
        {
            "Александровна", "Алексеевна", "Анатольевна", "Андреевна", "Борисовна",
            "Вадимовна", "Валентиновна", "Валерьевна", "Васильевна", "Викторовна",
            "Владимировна", "Владиславовна", "Геннадьевна", "Георгиевна", "Григорьевна",
            "Даниловна", "Денисовна", "Дмитриевна", "Евгеньевна", "Ивановна"
        };

        private readonly Random _random;

        public SlavicNameGenerator()
        {
            _random = new Random();
        }

        public string GenerateFullName()
        {
            var isMale = _random.Next(2) == 0;
            var firstName = isMale 
                ? MaleFirstNames[_random.Next(MaleFirstNames.Length)]
                : FemaleFirstNames[_random.Next(FemaleFirstNames.Length)];
            
            var lastName = LastNames[_random.Next(LastNames.Length)];
            if (!isMale) lastName += "а"; // Женская форма фамилии
            
            var patronymic = isMale
                ? MalePatronymics[_random.Next(MalePatronymics.Length)]
                : FemalePatronymics[_random.Next(FemalePatronymics.Length)];

            return $"{lastName} {firstName} {patronymic}";
        }

        public string GenerateFirstName()
        {
            var isMale = _random.Next(2) == 0;
            return isMale 
                ? MaleFirstNames[_random.Next(MaleFirstNames.Length)]
                : FemaleFirstNames[_random.Next(FemaleFirstNames.Length)];
        }

        public string GenerateLastName()
        {
            var isMale = _random.Next(2) == 0;
            var lastName = LastNames[_random.Next(LastNames.Length)];
            return isMale ? lastName : lastName + "а";
        }

        public string GeneratePatronymic()
        {
            var isMale = _random.Next(2) == 0;
            return isMale
                ? MalePatronymics[_random.Next(MalePatronymics.Length)]
                : FemalePatronymics[_random.Next(FemalePatronymics.Length)];
        }
    }
}
