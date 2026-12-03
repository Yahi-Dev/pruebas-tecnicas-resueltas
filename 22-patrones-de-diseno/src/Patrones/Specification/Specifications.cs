// PARA USAR ESTE ARCHIVO
// Qué hace: SPECIFICATION. Cada regla de negocio ("cuenta activa", "saldo menor que X") es una clase con su
//           expresión. Se combinan con And / Or / Not y la misma regla sirve para dos cosas: filtrar en la base
//           (EF Core la traduce a WHERE) y revisar un objeto que ya está en memoria (EsSatisfechaPor).
// Dónde va: Specification/ (en una API, Domain/ o Application/)
// Uso: repositorio.ListarAsync(new CuentaActivaSpec().And(new SaldoMenorQueSpec(5_000m)))
// VA CONECTADO CON: Repositorio/Repositorios.cs (ListarAsync recibe una Specification).

using System.Linq.Expressions;
using Patrones.Dominio;

namespace Patrones.Specification;

public abstract class Specification<T>
{
    private Func<T, bool>? _compilada;

    // OJO: Expression<Func<...>> y no Func<...>: con Func, EF Core no puede leer la regla y trae TODA la tabla para
    //      filtrar en memoria.
    public abstract Expression<Func<T, bool>> Criterio { get; }

    public bool EsSatisfechaPor(T entidad) => (_compilada ??= Criterio.Compile())(entidad);

    public Specification<T> And(Specification<T> otra) => new Combinada(this, otra, Expression.AndAlso);

    public Specification<T> Or(Specification<T> otra) => new Combinada(this, otra, Expression.OrElse);

    public Specification<T> Not() => new Negada(this);

    private sealed class Combinada(Specification<T> izquierda, Specification<T> derecha,
        Func<Expression, Expression, BinaryExpression> unir) : Specification<T>
    {
        public override Expression<Func<T, bool>> Criterio
        {
            get
            {
                var izq = izquierda.Criterio;
                var der = derecha.Criterio;

                // SIN ESTO NO FUNCIONA: cada expresión trae su propio parámetro "c". Si se juntan sin pasar la derecha
                // al parámetro de la izquierda, EF Core falla con "The LINQ expression 'c' could not be translated".
                var cuerpoDerecho = new CambiarParametro(der.Parameters[0], izq.Parameters[0]).Visit(der.Body);
                return Expression.Lambda<Func<T, bool>>(unir(izq.Body, cuerpoDerecho), izq.Parameters[0]);
            }
        }
    }

    private sealed class Negada(Specification<T> original) : Specification<T>
    {
        public override Expression<Func<T, bool>> Criterio
        {
            get
            {
                // OJO: Criterio se lee UNA vez. Cada lectura arma una expresión nueva con otro parámetro "c": el cuerpo
                //      de una lectura con el parámetro de otra da el mismo "could not be translated".
                var criterio = original.Criterio;
                return Expression.Lambda<Func<T, bool>>(Expression.Not(criterio.Body), criterio.Parameters);
            }
        }
    }
}

file sealed class CambiarParametro(ParameterExpression viejo, ParameterExpression nuevo) : ExpressionVisitor
{
    protected override Expression VisitParameter(ParameterExpression node) => node == viejo ? nuevo : node;
}

// Las reglas. CAMBIA AQUÍ: una regla nueva es una clase de tres líneas.
public sealed class CuentaActivaSpec : Specification<Cuenta>
{
    public override Expression<Func<Cuenta, bool>> Criterio => c => c.Activa;
}

public sealed class TipoCuentaSpec(TipoCuenta tipo) : Specification<Cuenta>
{
    public override Expression<Func<Cuenta, bool>> Criterio => c => c.Tipo == tipo;
}

public sealed class SaldoMenorQueSpec(decimal monto) : Specification<Cuenta>
{
    public override Expression<Func<Cuenta, bool>> Criterio => c => c.Saldo < monto;
}

public sealed class SinMovimientosDesdeSpec(DateTime fecha) : Specification<Cuenta>
{
    public override Expression<Func<Cuenta, bool>> Criterio => c => c.UltimoMovimiento < fecha;
}
