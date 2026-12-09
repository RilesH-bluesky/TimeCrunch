@acceptance
Feature: Tasks
  A user records the work they need to do, keeps it up to date, and sees the most urgent
  work first, so they can decide what to do next.

  Dates are relative to the day the scenario runs ("today", "tomorrow", "in 3 days"),
  because the app ranks tasks against the real calendar.

  Rule: A task needs a title and a due date (REQ006)

    @REQ006 @AT-08
    Scenario: Creating a task
      Given Mia is signed in
      When Mia creates a task "Pay rent" due in 3 days
      Then Mia's task list shows "Pay rent" due in 3 days

    @REQ006 @AT-09
    Scenario: A task without a due date is not saved
      Given Mia is signed in
      When Mia creates a task "Pay rent" with no due date
      Then Mia is told "Due Date is required"
      And Mia has no tasks

  Rule: Task details can be changed and the changes are kept (REQ007-REQ009)

    @REQ007 @AT-10
    Scenario: Renaming a task
      Given Mia is signed in
      And Mia has a task "Draft essay" due tomorrow
      When Mia renames the task "Draft essay" to "Final essay"
      Then Mia's task list shows "Final essay" due tomorrow
      And Mia does not have the task "Draft essay"

    @AT-10
    Scenario Outline: Changing a task's <field> from the list
      Given Mia is signed in
      And Mia has a task "Study" due tomorrow
      When Mia sets the <field> of "Study" to "<value>"
      Then the <field> of "Study" is still "<value>" when Mia comes back later

      @REQ008
      Examples: Status
        | field  | value       |
        | status | In Progress |

      @REQ009
      Examples: Priority
        | field    | value |
        | priority | High  |

  Rule: The most urgent work comes first: due date, then priority, then harder first

    @Ranking @AT-11
    Scenario: Tasks are ranked by due date, then priority, then difficulty
      Given Mia is signed in
      And Mia has these tasks:
        | title         | due       | priority | difficulty |
        | Tomorrow easy | tomorrow  | High     | Easy       |
        | Later         | in 3 days |          |            |
        | Tomorrow hard | tomorrow  | High     | Hard       |
        | Today         | today     |          |            |
        | Tomorrow low  | tomorrow  | Low      |            |
      When Mia looks at her tasks
      Then her tasks are listed in this order:
        | title         |
        | Today         |
        | Tomorrow hard |
        | Tomorrow easy |
        | Tomorrow low  |
        | Later         |

    @Ranking @AT-11
    Scenario: Completed tasks are listed after open tasks
      Given Mia is signed in
      And Mia has a task "Done first" due today
      And Mia has a task "Still to do" due in 5 days
      When Mia marks "Done first" as Completed
      Then her tasks are listed in this order:
        | title       |
        | Still to do |
        | Done first  |

    @Overview @AT-12
    Scenario: The overview shows only the five most urgent open tasks
      Given Mia is signed in
      And Mia has 7 open tasks due on each of the next 7 days
      And Mia has a completed task "Finished already" due today
      When Mia looks at her overview
      Then her overview lists these tasks in this order:
        | title  |
        | Task 1 |
        | Task 2 |
        | Task 3 |
        | Task 4 |
        | Task 5 |

  Rule: A task is deleted only after the user confirms (REQ012)

    @REQ012 @AT-19
    Scenario: Confirming the delete removes the task for good
      Given Mia is signed in
      And Mia has a task "Old chore" due today
      When Mia deletes "Old chore" and confirms
      Then Mia does not have the task "Old chore"

    @REQ012 @AT-19
    Scenario: Cancelling the delete keeps the task
      Given Mia is signed in
      And Mia has a task "Old chore" due today
      When Mia deletes "Old chore" but cancels
      Then Mia still has the task "Old chore"
