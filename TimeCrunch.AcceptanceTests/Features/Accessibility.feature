@acceptance @Usability
Feature: Accessibility
  The app follows basic web accessibility standards so that people using screen readers or
  the keyboard can use it (PID 10.3, Usability quality attribute).

  The automated check uses axe-core. It finds missing labels, names, roles and contrast
  problems; it does not replace trying the app with real users (see the manual usability
  check in the README).

  @AT-20
  Scenario Outline: The <page> page has no serious accessibility problems
    Given Mia is signed in
    And Mia has a task "Sample task" due tomorrow
    When Mia opens the <page> page
    Then the page has no serious or critical accessibility problems

    Examples:
      | page      |
      | Overview  |
      | Tasks     |
      | Goals     |
      | Journal   |
      | Analytics |
      | Profile   |

  @AT-20
  Scenario Outline: The <page> page has no serious accessibility problems before sign-in
    When a visitor opens the <page> page
    Then the page has no serious or critical accessibility problems

    Examples:
      | page           |
      | Log in         |
      | Create Account |
