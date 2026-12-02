;;;; A small Common Lisp program: totals a list of amounts and prints a greeting.
#| A block comment
   runs over several lines. |#

(defpackage :totals
  (:use :common-lisp)
  (:export #:sum-amounts))

(in-package :totals)

(defparameter *greeting* "Hello from iTerminal")
(defconstant +max-items+ 100)

(defun sum-amounts (amounts)
  "Adds up AMOUNTS, ignoring anything that is not a number."
  (let ((total 0.0d0)
        (count 0))
    (dolist (amount amounts)
      (when (numberp amount)
        (incf total amount)
        (incf count)))
    (values total count)))

(defun report (amounts)
  (multiple-value-bind (total count) (sum-amounts amounts)
    (format t "~a~%Items: ~d total: ~,2f~%" *greeting* count total)
    (if (> count +max-items+)
        (error "too many items: ~d" count)
        (loop for amount in amounts
              when (minusp amount) do (warn "negative amount ~a" amount)))))

(report '(1.5 2.0 -4.25 1.0e3 12))
