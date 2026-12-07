/-
  A small Lean 4 proof: the sum of the first n odd numbers is n squared.

      1 = 1 * 1
      1 + 3 = 2 * 2
      1 + 3 + 5 = 3 * 3
      1 + 3 + 5 + 7 = 4 * 4

  The sum is defined by recursion, and the claim is proved by induction on n.
  This file uses only Lean 4's core library, so it needs no Mathlib.
-/

/-- The sum of the first `n` odd numbers, 1 + 3 + ... + (2n - 1). -/
def oddSum : Nat → Nat
  | 0 => 0
  | n + 1 => oddSum n + (2 * n + 1)

-- Checked by the kernel: the first ten odd numbers add up to 100.
example : oddSum 10 = 100 := by rfl

theorem oddSum_eq_square (n : Nat) : oddSum n = n * n := by
  induction n with
  | zero => rfl
  | succ k ih =>
    -- After unfolding, the goal is  k * k + (2 * k + 1) = (k + 1) * (k + 1).
    simp only [oddSum, ih, Nat.add_mul, Nat.mul_add, Nat.mul_one, Nat.one_mul]
    omega
