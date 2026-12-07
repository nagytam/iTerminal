# Julia: a small module with a parametric type, multiple dispatch and a macro.
module Geometry

export Shape, Circle, Rectangle, area, describe

abstract type Shape end

struct Circle <: Shape
    radius::Float64
end

struct Rectangle{T<:Real} <: Shape
    width::T
    height::T
end

area(c::Circle) = π * c.radius^2
area(r::Rectangle) = r.width * r.height

function describe(s::Shape)
    return "$(typeof(s)) with area $(round(area(s); digits=2))"
end

"""
    total_area(shapes)

Sum the areas of a collection of shapes.
"""
function total_area(shapes::AbstractVector{<:Shape})
    total = 0.0
    for s in shapes
        total += area(s)
    end
    return total
end

end # module

using .Geometry

shapes = [Circle(1.0), Rectangle(2, 3), Rectangle(1.5, 4.0)]
for s in shapes
    println(describe(s))
end

#= A block comment
   spanning two lines. =#
result = if total_area(shapes) > 10
    "large"
else
    "small"
end
println("total: ", round(total_area(shapes); digits=3), " (", result, ")")

macro twice(ex)
    quote
        $(esc(ex))
        $(esc(ex))
    end
end

counter = Ref(0)
@twice counter[] += 1
println("counter = ", counter[])
