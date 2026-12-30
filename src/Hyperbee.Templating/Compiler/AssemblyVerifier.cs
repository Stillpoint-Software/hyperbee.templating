using System.Collections.Immutable;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;

namespace Hyperbee.Templating.Compiler;

// Checks a compiled expression against an allowlist.
//
// The check reads the compiled assembly and not the source. An assembly has to name every outside
// member it uses, whether the source calls it directly, through an operator or a conversion, in a
// foreach, or from code that the compiler generates. So no way of writing a call can hide it.

internal static class AssemblyVerifier
{
    public static void Verify( Stream assembly, ExpressionAllowlist allowlist )
    {
        using var peReader = new PEReader( assembly, PEStreamOptions.LeaveOpen );
        var reader = peReader.GetMetadataReader();

        if ( reader.GetTableRowCount( TableIndex.ImplMap ) > 0 )
            throw new ExpressionNotAllowedException( "The expression calls native code, which is not allowed." );

        // The compiler puts these on every assembly. An expression has no way to add one.
        var assemblyAttributes = reader.GetCustomAttributes( EntityHandle.AssemblyDefinition )
            .Concat( reader.GetCustomAttributes( EntityHandle.ModuleDefinition ) )
            .Select( handle => reader.GetCustomAttribute( handle ).Constructor )
            .ToHashSet();

        foreach ( var handle in reader.MemberReferences.Where( handle => !assemblyAttributes.Contains( handle ) ) )
        {
            var member = reader.GetMemberReference( handle );

            var type = GetParentType( reader, member.Parent );

            if ( type != typeof( OwnType ) )
                allowlist.Check( type, reader.GetString( member.Name ) );
        }

        var typeNames = new TypeCollector();

        for ( var row = 1; row <= reader.GetTableRowCount( TableIndex.TypeSpec ); row++ )
            CheckAll( reader.GetTypeSpecification( MetadataTokens.TypeSpecificationHandle( row ) ).DecodeSignature( typeNames, null ) );

        for ( var row = 1; row <= reader.GetTableRowCount( TableIndex.MethodSpec ); row++ )
        {
            foreach ( var types in reader.GetMethodSpecification( MetadataTokens.MethodSpecificationHandle( row ) ).DecodeSignature( typeNames, null ) )
                CheckAll( types );
        }

        return;

        void CheckAll( ImmutableArray<Type> types )
        {
            foreach ( var type in types.Where( type => type != typeof( OwnType ) ) )
                allowlist.Check( type );
        }
    }

    // Stands for a type that the expression itself defines, such as an anonymous type.
    private static class OwnType;

    private static Type GetParentType( MetadataReader reader, EntityHandle parent ) => parent.Kind switch
    {
        HandleKind.TypeReference => TypeCollector.Resolve( reader, (TypeReferenceHandle) parent ),
        HandleKind.TypeSpecification => reader.GetTypeSpecification( (TypeSpecificationHandle) parent )
            .DecodeSignature( new TypeCollector(), null )
            .First(),
        _ => throw new ExpressionNotAllowedException( $"The expression uses a member of a {parent.Kind}, which is not allowed." )
    };

    // Decodes a signature to the outside types that it names: List<int[]> is List<> and int.
    private sealed class TypeCollector : ISignatureTypeProvider<ImmutableArray<Type>, object>
    {
        public static Type Resolve( MetadataReader reader, TypeReferenceHandle handle )
        {
            var reference = reader.GetTypeReference( handle );
            var name = reader.GetString( reference.Name );

            if ( reference.ResolutionScope.Kind == HandleKind.TypeReference )
                return Resolve( reader, (TypeReferenceHandle) reference.ResolutionScope ).GetNestedType( name, System.Reflection.BindingFlags.Public )
                    ?? throw new ExpressionNotAllowedException( $"The expression uses {name}, which cannot be resolved." );

            var fullName = reference.Namespace.IsNil ? name : $"{reader.GetString( reference.Namespace )}.{name}";
            var assemblyName = reader.GetAssemblyReference( (AssemblyReferenceHandle) reference.ResolutionScope ).GetAssemblyName().FullName;

            return Type.GetType( $"{fullName}, {assemblyName}" )
                ?? throw new ExpressionNotAllowedException( $"The expression uses {fullName}, which cannot be resolved." );
        }

        public ImmutableArray<Type> GetTypeFromReference( MetadataReader reader, TypeReferenceHandle handle, byte rawTypeKind ) => [Resolve( reader, handle )];
        public ImmutableArray<Type> GetPrimitiveType( PrimitiveTypeCode typeCode ) => [Type.GetType( $"System.{typeCode}", throwOnError: true )!];
        public ImmutableArray<Type> GetGenericInstantiation( ImmutableArray<Type> genericType, ImmutableArray<ImmutableArray<Type>> typeArguments ) =>
            [.. genericType, .. typeArguments.SelectMany( types => types )];

        public ImmutableArray<Type> GetTypeFromDefinition( MetadataReader reader, TypeDefinitionHandle handle, byte rawTypeKind ) => [typeof( OwnType )];
        public ImmutableArray<Type> GetGenericMethodParameter( object genericContext, int index ) => [];
        public ImmutableArray<Type> GetGenericTypeParameter( object genericContext, int index ) => [];

        public ImmutableArray<Type> GetArrayType( ImmutableArray<Type> elementType, ArrayShape shape ) => elementType;
        public ImmutableArray<Type> GetSZArrayType( ImmutableArray<Type> elementType ) => elementType;
        public ImmutableArray<Type> GetByReferenceType( ImmutableArray<Type> elementType ) => elementType;
        public ImmutableArray<Type> GetPinnedType( ImmutableArray<Type> elementType ) => elementType;
        public ImmutableArray<Type> GetModifiedType( ImmutableArray<Type> modifier, ImmutableArray<Type> unmodifiedType, bool isRequired ) => unmodifiedType;

        public ImmutableArray<Type> GetPointerType( ImmutableArray<Type> elementType ) => throw PointerNotAllowed();
        public ImmutableArray<Type> GetFunctionPointerType( MethodSignature<ImmutableArray<Type>> signature ) => throw PointerNotAllowed();

        public ImmutableArray<Type> GetTypeFromSpecification( MetadataReader reader, object genericContext, TypeSpecificationHandle handle, byte rawTypeKind ) =>
            reader.GetTypeSpecification( handle ).DecodeSignature( this, genericContext );

        private static ExpressionNotAllowedException PointerNotAllowed() => new( "The expression uses a pointer, which is not allowed." );
    }
}
