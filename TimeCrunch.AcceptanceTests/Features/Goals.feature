@acceptance
Feature: Goals
  A user sets bigger goals, links the tasks that move them forward, and sees how far along
  each goal is.

  Rule: A goal is qualitative or quantitative; a quantitative goal needs a target above 0 (REQ013)

    @REQ013 @AT-16
    Scenario: Creating one goal of each kind
      Given Mia is signed in
      When Mia creates a qualitative goal "Be more organised"
      And Mia creates a quantitative goal "Read 12 books" with a target of 12
      Then Mia's goals include "Be more organised"
      And Mia's goals include "Read 12 books" at "0 of 12 (0%)"

    @REQ013 @AT-16
    Scenario: A quantitative goal with a target of 0 is refused
      Given Mia is signed in
      When Mia creates a quantitative goal "Run" with a target of 0
      Then Mia is told "Target must be greater than 0."

  Rule: Task progress and numeric progress are shown separately (REQ014-REQ016)

    @REQ016 @AT-17
    Scenario: A goal with four tasks, one of them done
      Given Mia is signed in
      And Mia has a quantitative goal "Get fit" with a target of 10 and progress of 3
      And "Get fit" has the tasks "Run 1", "Run 2", "Run 3" and "Run 4"
      And Mia has completed "Run 1"
      When Mia opens the goal "Get fit"
      Then the task progress reads "1 of 4 tasks completed (25%)"
      And the target progress reads "3 of 10 (30%)"

    @REQ015 @AT-26
    Scenario: An achieved goal moves below unfinished goals
      Given Mia is signed in
      And Mia has a qualitative goal "A first goal"
      And Mia has a qualitative goal "B second goal"
      When Mia marks the goal "A first goal" as Achieved
      Then her goals are listed in this order:
        | name          |
        | B second goal |
        | A first goal  |

    @REQ014 @AT-27
    Scenario: Renaming a goal
      Given Mia is signed in
      And Mia has a qualitative goal "Learn guitar"
      When Mia renames the goal "Learn guitar" to "Learn piano"
      Then Mia's goals include "Learn piano"
      And Mia's goals do not include "Learn guitar"
