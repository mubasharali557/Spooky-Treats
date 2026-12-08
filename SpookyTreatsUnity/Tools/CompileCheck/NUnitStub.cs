using System;
namespace NUnit.Framework {
  [AttributeUsage(AttributeTargets.Method)] public class TestAttribute : Attribute {}
  public class AssertionException : Exception { public AssertionException(string m) : base(m) {} }
  public static class Assert {
    static void F(string m, string user) { throw new AssertionException(m + (user != null ? " | " + user : "")); }
    public static void IsTrue(bool c, string m = null) { if (!c) F("expected true", m); }
    public static void IsFalse(bool c, string m = null) { if (c) F("expected false", m); }
    public static void AreEqual(object e, object a, string m = null) { if (!object.Equals(e, a)) F("expected " + e + " got " + a, m); }
    public static void Greater(int a, int b, string m = null) { if (!(a > b)) F(a + " not > " + b, m); }
    public static void GreaterOrEqual(int a, int b, string m = null) { if (!(a >= b)) F(a + " not >= " + b, m); }
    public static void Less(int a, int b, string m = null) { if (!(a < b)) F(a + " not < " + b, m); }
    public static void LessOrEqual(int a, int b, string m = null) { if (!(a <= b)) F(a + " not <= " + b, m); }
    public static void IsNotNull(object o, string m = null) { if (o == null) F("value is null", m); }
  }
}
