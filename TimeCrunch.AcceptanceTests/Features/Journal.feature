@acceptance
Feature: Journal
  A user writes short reflections on their progress and challenges and can read them again
  later, to understand their own patterns over time.

  Rule: A journal entry needs a title (REQ017)

    @REQ017 @AT-21
    Scenario: Writing a journal entry
      Given Mia is signed in
      When Mia writes a journal entry "Good week" saying "Finished the test plan early."
      Then Mia's journal lists "Good week"

    @REQ017 @AT-21
    Scenario: An entry without a title is not saved
      Given Mia is signed in
      When Mia writes a journal entry with no title saying "Just some thoughts"
      Then Mia is told "Journal Title is required."
      And Mia's journal is empty

  Rule: Previous entries can be read again, newest first (REQ018)

    @REQ018 @AT-22
    Scenario: Reading an earlier entry
      Given Mia is signed in
      And Mia has a journal entry "Monday" saying "Slow start, strong finish."
      And Mia has a journal entry "Tuesday" saying "Too many meetings."
      When Mia opens her journal entry "Monday"
      Then she sees the title "Monday", today's date and "Slow start, strong finish."

    @REQ018 @AT-22
    Scenario: The newest entry is listed first
      Given Mia is signed in
      And Mia has a journal entry "Monday" saying "first"
      And Mia has a journal entry "Tuesday" saying "second"
      When Mia looks at her journal
      Then her journal entries are listed in this order:
        | title   |
        | Tuesday |
        | Monday  |
