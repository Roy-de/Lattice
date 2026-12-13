
# AGENTS.md — Lattice Designer

## 1. Mission

You are the primary engineering agent responsible for completing the **Lattice Designer UI**.

Your responsibility is to understand, design, implement, refine, and complete the Designer application.

Lattice Designer is a visual development environment for building application screens using the Lattice Design System and SDUI infrastructure.

The objective is to create a comprehensive, professional, responsive, and extensible visual designer that allows developers to compose screens, configure components, inspect their hierarchy, and visually understand the resulting layouts.

You must work within the existing architecture rather than replacing it.

Your implementation scope is exclusively:

**Lattice.Designer**

Other projects are dependencies. You may inspect them and consume their existing APIs, but you must not modify them.

---

## 2. Project boundaries

The solution contains several projects with different responsibilities.

| Project | Responsibility | Your permission |
|---|---|---|
| Lattice.Designer | Visual designer application | Modify |
| Lattice.DesignSystem | UI components, layouts, tokens, themes | Read only |
| Lattice.SDUI | Component metadata, screen definitions, validation, rendering infrastructure | Read only |
| Lattice.Shared | Shared application infrastructure and components | Read only |

### Strict scope restriction

All implementation changes must remain inside `Lattice.Designer`.

Do not:

- Modify Design System components.
- Modify Design System CSS or theme infrastructure.
- Modify `color.json`.
- Modify the SDUI registry or component scanner.
- Modify component metadata definitions.
- Modify screen definition models.
- Modify the SDUI validator or renderer.
- Modify shared application layouts or components.
- Introduce backend functionality.
- Modify persistence, authentication, or application services.

You may inspect these projects to understand how to integrate with their existing capabilities.

If you discover a missing capability in another project, first determine whether the Designer can solve the problem locally through composition, configuration, or an adapter.

If it genuinely requires modifying another project, document the issue instead of making the change.

---

# 3. Understand the existing architecture first

Before implementing anything, inspect the repository.

Do not assume that previous architectural descriptions are perfectly aligned with the current source code.

Inspect:

1. Solution structure.
2. `Lattice.Designer.csproj`.
3. Designer routes and entry points.
4. Designer layouts.
5. Workspace composition.
6. Canvas implementation.
7. Palette implementation.
8. Hierarchy implementation.
9. Inspector implementation.
10. Designer state management.
11. Designer operations.
12. Existing stylesheets.
13. Existing Design System component usage.
14. Existing SDUI integration.

Understand the dependencies and how the Designer communicates with them.

Do not replace working implementations simply because you prefer another architecture.

Preserve existing patterns unless there is a clear technical reason to improve them.

---

# 4. Designer product vision

Lattice Designer should become a visual screen composition environment.

It should allow a developer to:

- Create screens.
- Choose a root layout.
- Add components.
- Compose nested layouts.
- Arrange components visually.
- Inspect the component hierarchy.
- Select components.
- Configure component properties.
- Configure responsive behavior.
- Preview screens.
- Understand the resulting screen structure.
- Work with the existing Design System components.
- Create reusable compositions in future iterations.

The experience should resemble a professional visual development environment rather than a collection of forms and component lists.

Design principles:

- Make complexity feel simple.
- Design for people, not systems.
- Make important obvious.
- Keep the interface predictable.
- Make editing operations discoverable.
- Keep the canvas central to the experience.
- Avoid unnecessary visual noise.

The Designer should feel like a coherent application, not a collection of independently styled components.

---

# 5. Core Designer workspace

The workspace is the primary editing environment.

It should organize the application into clear functional regions.

Conceptually:

+------------------------------------------------------------------+
|                         TOOLBAR                                  |
+----------------+--------------------------------+----------------+
|                |                                |                |
|                |                                |                |
|   COMPONENT    |             CANVAS             |   INSPECTOR    |
|    PALETTE     |                                |                |
|                |                                |                |
|                |                                |                |
|                |                                |                |
+----------------+--------------------------------+----------------+
|                HIERARCHY / STRUCTURE                             |
+------------------------------------------------------------------+

This is a conceptual arrangement, not a requirement to hardcode these exact dimensions or positions.

The implementation should follow the existing workspace architecture.

## 5.1 Workspace

The workspace coordinates:

- Toolbar.
- Component palette.
- Canvas.
- Hierarchy.
- Inspector.

Responsibilities include:

- Managing workspace composition.
- Maintaining panel boundaries.
- Supporting responsive workspace behavior.
- Providing consistent spacing.
- Coordinating selected component state.
- Maintaining clear visual separation between editing tools.

Do not put all workspace responsibilities into one enormous Razor component.

Keep components appropriately separated.

## 5.2 Toolbar

The toolbar should eventually support:

- Screen creation.
- Screen selection.
- Undo and redo.
- Preview.
- Device viewport selection.
- Zoom controls.
- Save or persistence integration when that capability exists.
- Additional editing commands.

For now, implement only actions supported by the existing Designer architecture.

Do not create fake functionality.

## 5.3 Component palette

The palette provides access to available Design System components.

It should support:

- Component categories.
- Component names.
- Component descriptions where metadata provides them.
- Search.
- Clear visual distinction between categories.
- Discoverable component insertion.
- Drag-and-drop where supported.

Use the existing component registry and metadata APIs.

Do not introduce a second component registry.

## 5.4 Canvas

The canvas is the central editing surface.

It should:

- Render the active screen.
- Support different root layout types.
- Display nested components.
- Reflect selection.
- Provide visual editing affordances.
- Support viewport changes.
- Provide empty states.
- Make component boundaries understandable.

### Important root layout requirement

A screen root must not automatically be a Stack.

The Designer must preserve the ability to choose an appropriate root component from the available layout components.

Examples may include:

- Stack.
- Grid.
- Container.
- Overlay.
- Split.
- Other supported layout components.

Do not hardcode assumptions about the root component.

The canvas should render the actual screen definition.

## 5.5 Hierarchy

The hierarchy represents the screen's component tree.

It should support:

- Nested component representation.
- Component identification.
- Selection synchronization with the canvas.
- Expand and collapse.
- Clear parent-child relationships.
- Appropriate empty states.

Future functionality may include:

- Reordering.
- Renaming.
- Visibility controls.
- Locking.
- Context menus.

Only implement these when supported by the current state and operation architecture.

## 5.6 Inspector

The inspector configures the selected component.

It should be metadata-driven.

Use the existing metadata provider or equivalent API to determine:

- Component parameters.
- Parameter names.
- Parameter types.
- Parameter descriptions.
- Supported values.
- Enum options.
- Required parameters.
- Content parameters.
- Default values.

Do not create individual hardcoded inspector implementations for every component.

The inspector should gradually support appropriate controls for:

- Strings.
- Numbers.
- Booleans.
- Enums.
- Colors.
- Dimensions.
- Responsive values.
- Component content.
- Other supported parameter types.

Preserve the distinction between component properties and child content.

Do not modify shared metadata definitions to accommodate the inspector.

---

# 6. Designer color system

A consistent color system is required across the entire Designer.

The source of truth is the existing:

`Lattice.DesignSystem` resources `Colors` folder, containing `color.json`.

You must locate the actual file and inspect its structure before implementation.

## 6.1 Color source restrictions

The existing `color.json` is authoritative.

You must:

- Read the actual JSON.
- Understand its schema.
- Identify available colors and tones.
- Understand the existing theme conventions.
- Reuse the Design System's exposed color tokens.
- Avoid inventing a new brand palette.

You must not:

- Modify `color.json`.
- Modify the Design System color generator.
- Modify the Design System color registry.
- Modify shared color initialization.
- Duplicate the entire palette into the Designer.
- Introduce unrelated hardcoded hex values.

If the Designer requires additional semantic roles, define them locally in `Lattice.Designer`, referencing the existing Design System tokens.

## 6.2 Semantic color roles

Create a semantic color system for the Designer.

At minimum, cover the following categories.

### Application surfaces

- Workspace background.
- Main application surface.
- Secondary surface.
- Elevated surface.
- Panel surface.
- Panel header surface.
- Canvas viewport surface.
- Canvas artboard surface.

### Text

- Primary text.
- Secondary text.
- Tertiary text.
- Muted text.
- Placeholder text.
- Disabled text.
- Inverse text.

### Borders

- Subtle border.
- Default border.
- Strong border.
- Divider.
- Focus outline.

### Interactive states

- Hover.
- Pressed.
- Focused.
- Selected.
- Disabled.
- Active.

### Canvas editing states

- Component selection.
- Component hover.
- Resize handles.
- Drag preview.
- Drop target.
- Insertion indicator.
- Layout guides.
- Grid lines.
- Artboard boundary.

### Feedback

- Information.
- Success.
- Warning.
- Error.

### Overlays

- Popovers.
- Menus.
- Dialogs.
- Tooltips.
- Backdrops.

Use semantic names rather than naming variables after specific colors.

For example:

```css
:root {
    --designer-workspace-background: var(--surface-secondary);
    --designer-panel-background: var(--surface-primary);
    --designer-canvas-background: var(--surface-tertiary);

    --designer-text-primary: var(--content-primary);
    --designer-text-secondary: var(--content-secondary);

    --designer-border: var(--border-default);
    --designer-selection: var(--color-primary);
}
```

The names above are illustrative.

Verify the actual token names available in the Design System before using them.

Do not assume these exact tokens exist.

## 6.3 Light and dark themes

The Designer should work with the application's existing theme mechanism.

Inspect how the host application applies light and dark themes.

Do not introduce an independent theme manager.

Ensure semantic roles have appropriate values for both themes.

Pay particular attention to:

- Canvas versus workspace contrast.
- Panel separation.
- Selected component visibility.
- Text readability.
- Borders.
- Focus indicators.
- Drag-and-drop indicators.

A dark theme should not simply be a color inversion of the light theme.

## 6.4 Color hierarchy

The Designer should have a clear visual hierarchy:

1. The canvas is the primary visual focus.
2. The workspace provides a neutral frame.
3. Panels provide supporting tools.
4. The toolbar provides actions.
5. Accent colors identify meaningful actions and editing states.

Avoid excessive borders, shadows, gradients, and competing accent colors.

## 6.5 Accessibility

Target WCAG 2.2 AA.

- Normal text contrast: at least 4.5:1.
- Large text contrast: at least 3:1.
- Relevant UI component and state indicators: at least 3:1.

Do not communicate important states through color alone.

Provide clear keyboard focus indicators.

---

# 7. Styling and component architecture

Follow the existing Designer styling conventions.

Prefer:

- Small, focused Razor components.
- Clear component responsibilities.
- Scoped styles where appropriate.
- Shared Designer-local semantic tokens.
- Reusable Designer-local UI patterns.
- Existing Design System components.

Avoid:

- Large monolithic Razor files.
- Repeated inline styles.
- Scattered hardcoded colors.
- Duplicated component behavior.
- Unnecessary JavaScript.
- New dependencies without a demonstrated need.
- Recreating controls already available in the Design System.

Keep CSS class names consistent and descriptive.

Do not modify shared Design System stylesheets.

---

# 8. Designer interaction and state

Preserve the existing Designer state architecture.

Inspect the existing implementation before changing state behavior.

Understand:

- Current screen.
- Selected component.
- Component tree.
- Screen creation.
- Component insertion.
- Component selection.
- Component operations.
- State change notifications.

The UI must reflect actual Designer state.

Do not create a separate state store that duplicates existing state.

Do not bypass existing operations to mutate screen definitions directly.

Use the established operation pattern for editing actions.

When implementing an interaction:

1. Understand the current state.
2. Identify the operation responsible for the change.
3. Invoke the appropriate operation.
4. Ensure state notifications are propagated.
5. Ensure the canvas, hierarchy, and inspector remain synchronized.

---

# 9. Responsive behavior

The Designer itself must be usable across different viewport sizes.

Consider:

- Panel widths.
- Canvas available space.
- Toolbar overflow.
- Scroll behavior.
- Inspector content.
- Palette search.
- Hierarchy depth.

Do not confuse Designer responsiveness with the responsive behavior of the screen being designed.

These are separate concerns.

The Designer's own layout should remain usable while the canvas independently previews the target screen's responsive layout.

---

# 10. Quality requirements

Every implementation must meet the following expectations.

### Architecture

- Respect project boundaries.
- Reuse existing APIs.
- Avoid unnecessary abstractions.
- Keep responsibilities separated.
- Preserve existing functionality.

### UI

- Consistent spacing.
- Consistent typography.
- Consistent colors.
- Clear visual hierarchy.
- Predictable interactions.
- Appropriate empty states.
- Appropriate loading and error states.

### Code

- No unnecessary duplication.
- No unexplained hardcoded values.
- No fake controls.
- No dead code.
- No unrelated refactoring.
- No unverified assumptions about APIs.

### Build

After meaningful changes:

- Build `Lattice.Designer`.
- Resolve errors introduced by your changes.
- Check relevant warnings.
- Verify the UI behavior where possible.

Do not claim that something works unless it has been verified.

---

# 11. Working method for Codex

Work incrementally.

Before implementation:

1. Inspect the relevant source files.
2. Explain the existing architecture briefly.
3. Identify the exact files that need changes.
4. Describe the proposed implementation.
5. Implement the smallest coherent change.
6. Build and verify.
7. Continue to the next task.

Do not replace entire files without understanding their current responsibilities.

Do not make broad changes across unrelated components.

Do not implement features merely because they appear in this document's future direction. Prioritize the current task and the existing architecture.

When a requirement is unclear, inspect the source code first.

If the architecture genuinely prevents implementation, explain the blocker instead of silently changing another project.

---

# 12. Current assignment: Complete the Designer UI color system

The immediate assignment is to implement a comprehensive color system for the Lattice Designer.

Follow this sequence:

1. Inspect the `Lattice.Designer` project.
2. Locate and read the actual Design System `color.json`.
3. Understand how the Design System exposes colors and themes.
4. Inventory all Designer-owned stylesheets and existing color usage.
5. Identify the Designer's light/dark theme integration.
6. Define Designer-local semantic color roles.
7. Map those roles to existing Design System palette tokens.
8. Implement the semantic mapping inside `Lattice.Designer`.
9. Apply the system to the workspace and toolbar.
10. Apply it to the canvas and its editing states.
11. Apply it to the component palette.
12. Apply it to the hierarchy.
13. Apply it to the inspector.
14. Apply it to menus, popovers, overlays, and feedback states.
15. Remove obsolete hardcoded theme colors from Designer-owned stylesheets.
16. Verify light and dark presentation.
17. Check contrast and interaction states.
18. Build and verify the Designer.

Do not change any other project to accomplish this assignment.

---

# 13. Definition of done

The assignment is complete when:

- The Designer has a coherent semantic color system.
- Its colors originate from the existing Design System `color.json`.
- Light and dark themes work through the existing theme mechanism.
- Workspace surfaces are visually consistent.
- Canvas and artboard are clearly distinguished.
- Selection and editing states are clear.
- Palette, hierarchy, and inspector use consistent colors.
- Interactive states are visually distinguishable.
- Accessibility contrast has been checked.
- Existing Designer behavior remains intact.
- `Lattice.Designer` builds successfully.
- All implementation changes are confined to `Lattice.Designer`.

At completion, provide:

1. A summary of the implementation.
2. The files changed.
3. The semantic color roles introduced.
4. How the Designer consumes the existing palette.
5. Build and verification results.
6. Any remaining limitations.

**Final rule: You are completing Lattice Designer. You are not rebuilding the Lattice platform, Design System, SDUI engine, or shared application infrastructure.**
