using System.Collections.Generic;
namespace Sample;
public interface ILearner { void Study(); }
public abstract class Person { public string Name { get; set; } = ""; }
public class Student : Person, ILearner { public Group? Group { get; set; } public void Study() {} }
public class Teacher : Person { public string Subject { get; set; } = ""; }
public class Group { public List<Student> Students { get; } = new(); }
