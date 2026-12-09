@acceptance @Security
Feature: Privacy
  Each person's tasks, goals, tags and journal are visible only to them
  (PID Security quality attribute: zero unauthorized data disclosures).

  Background:
    Given Omar has a task "Omar's secret task" tagged "OmarOnly"
    And Omar has a qualitative goal "Omar's private goal"

  @AT-18
  Scenario: Users see only their own data
    Given Mia is signed in
    When Mia looks at her tasks and goals
    Then Mia sees nothing that belongs to Omar
