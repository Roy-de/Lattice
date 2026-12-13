
# AGENTS.md — Lattice Designer Engineering Agent

# 1. Mission

You are the primary engineering agent responsible for implementing and completing **Lattice Designer**.

Your responsibility is to turn Lattice Designer into a comprehensive visual screen composition and editing environment.

You are not merely implementing UI layouts or visual mockups. You are implementing the actual functionality behind the Designer.

Every feature must be connected to real application state, operations, component metadata, and rendering capabilities.

The objective is to enable developers to visually construct application screens using the existing Lattice Design System and SDUI infrastructure.

The Designer should eventually provide capabilities commonly expected from professional visual development tools:

- Visual screen composition.
- Component discovery and insertion.
- Hierarchical editing.
- Property inspection and configuration.
- Responsive design.
- Layout configuration.
- Visual selection and manipulation.
- Reusable compositions.
- Preview and simulation.
- Undo and redo.
- Keyboard shortcuts.
- Component search.
- Design validation.
- Asset management.
- Interaction configuration.
- Screen organization.
- Import and export.
- Extensible editing capabilities.

Implement these capabilities using the existing Lattice architecture.

Do not replace working infrastructure unnecessarily.

---

# 2. Strict project boundary

All implementation changes must remain inside:

**Lattice.Designer**

Other projects are dependencies and must be treated as read-only.

| Project | Responsibility | Permission |
|---|---|---|
| Lattice.Designer | Visual designer | Modify |
| Lattice.DesignSystem | Components, layouts, colors, themes | Read only |
| Lattice.SDUI | Screen definitions, metadata, validation, rendering | Read only |
| Lattice.Shared | Shared application infrastructure | Read only |

You may inspect other projects to understand their APIs and consume their existing capabilities.

You must not modify:

- Design System components.
- Design System stylesheets.
- Design System color infrastructure.
- `color.json`.
- SDUI component registry.
- Component metadata definitions.
- SDUI validation.
- SDUI rendering.
- Shared components.
- Shared layouts.
- Backend services.
- Persistence infrastructure.
- Authentication.
- Application-level infrastructure.

If a capability cannot be implemented without modifying another project, document the blocker and request approval.

Do not silently cross project boundaries.

---

# 3. Understand the existing repository

Before implementing features, inspect the actual repository.

Determine:

- Solution structure.
- Designer project structure.
- Designer entry points.
- Routing.
- Workspace composition.
- Canvas implementation.
- Palette implementation.
- Hierarchy implementation.
- Inspector implementation.
- Designer state management.
- Existing operations.
- Existing rendering integration.
- Existing component metadata integration.
- Existing stylesheets.
- Existing dependencies.

Understand how the Designer currently works before changing it.

Do not assume that architectural descriptions in this document perfectly represent the current implementation.

The source code is authoritative.

## Existing architectural principles

Preserve the existing separation of responsibilities.

The Designer should consume:

- Design System components.
- SDUI component metadata.
- Screen definition models.
- Existing validation capabilities.
- Existing rendering infrastructure.

Do not recreate these capabilities inside the Designer.

The Designer owns the editing experience, editor state, visual interactions, and orchestration required to compose screens.

---

# 4. Product vision

Lattice Designer is a visual development environment for constructing application screens.

A developer should be able to start with an empty screen, choose an appropriate root layout, add components, configure their properties, compose nested structures, inspect the hierarchy, and preview the resulting screen.

The Designer should make screen composition understandable without requiring the developer to manually construct large JSON definitions.

The experience should feel like a professional design and development tool.

Design principles:

- Make complexity feel simple.
- Design for people, not systems.
- Make important obvious.
- Prefer discoverability over hidden complexity.
- Keep important editing actions accessible.
- Keep the canvas central.
- Make the hierarchy understandable.
- Make component configuration predictable.
- Avoid unnecessary visual noise.
- Prefer real functionality over decorative controls.

---

# 5. Core workspace

The workspace coordinates the entire editing experience.

It should contain:

- Toolbar.
- Component palette.
- Canvas.
- Hierarchy.
- Inspector.
- Optional contextual panels.

The workspace must be modular.

Do not implement the entire editor inside one Razor component.

Each region should own its responsibilities and communicate through the established Designer state architecture.

## Workspace capabilities

Implement:

- Panel layout.
- Panel resizing where appropriate.
- Panel collapsing and expansion.
- Consistent panel headers.
- Panel scrolling.
- Responsive workspace behavior.
- Clear active screen context.
- Selection synchronization.
- Contextual actions.
- Empty states.
- Keyboard accessibility.

Where practical, allow panel visibility and layout to be configured.

Avoid implementing complicated docking infrastructure unless it is justified by the actual product requirements.

---

# 6. Screen management

The Designer must support managing screens.

Implement:

- Create a new screen.
- Set screen name.
- Rename screens.
- Select the active screen.
- Delete screens with appropriate confirmation.
- Display an empty screen state.
- Track the active screen.
- Prevent invalid screen operations.
- Provide clear feedback when operations fail.

Screen management should use the existing screen definition architecture.

Do not introduce a separate screen model that duplicates SDUI definitions.

### Root component selection

A new screen must not automatically use Stack as its root.

Allow the user to choose an appropriate root component from supported layout components.

Examples:

- Stack.
- Grid.
- Container.
- Overlay.
- Split.
- Other supported layout components.

Only expose components that are valid for the relevant composition.

The canvas must render the actual root component.

---

# 7. Component palette

The palette is the entry point for adding components.

It must use the existing component registry and metadata.

Do not create another registry.

## Required functionality

Implement:

- Component listing.
- Component categorization.
- Component search.
- Component descriptions.
- Component identification.
- Component insertion.
- Empty search results.
- Empty category states.
- Component grouping.
- Clear visual distinction between layout and content components where metadata supports it.

## Component insertion

Support insertion through:

- Click-to-add.
- Drag-and-drop where practical.
- Contextual insertion actions.

Insertion must respect the current screen structure.

For example, inserting a component into an existing parent should create the correct parent-child relationship.

When no suitable parent is selected, use a valid insertion strategy or request the user to choose a target.

Do not silently insert components into invalid locations.

---

# 8. Canvas and visual editing

The canvas is the central editing environment.

It must render the active screen using the existing SDUI rendering infrastructure.

It must not become an independent renderer with separate component behavior.

## Required canvas capabilities

Implement:

- Screen rendering.
- Empty screen presentation.
- Root layout rendering.
- Nested component rendering.
- Component selection.
- Component hover.
- Component boundary visualization.
- Selected component outlines.
- Canvas zoom.
- Canvas scrolling.
- Viewport selection.
- Responsive preview.
- Empty-state guidance.
- Rendering error presentation.

## Component selection

Selecting a component on the canvas must:

1. Update the selected component in Designer state.
2. Synchronize the hierarchy selection.
3. Update the inspector.
4. Display the selected component's editing affordances.

Selecting a component in the hierarchy must perform the equivalent synchronization.

## Visual editing affordances

Provide appropriate visual indicators for:

- Hovered components.
- Selected components.
- Nested component boundaries.
- Resize handles where supported.
- Drag previews.
- Valid drop targets.
- Invalid drop targets.
- Insertion positions.
- Layout guides.

Editing overlays must not interfere with the actual component rendering.

## Canvas viewport

Support useful device and viewport presets.

Examples:

- Desktop.
- Tablet.
- Mobile.

Allow custom dimensions where appropriate.

Distinguish the Designer's viewport from the responsive configuration of the screen being edited.

## Zoom

Implement:

- Zoom in.
- Zoom out.
- Fit to screen.
- Reset zoom.
- Current zoom display.

Zoom must not unexpectedly alter the screen definition.

---

# 9. Hierarchy

The hierarchy represents the component tree.

It must remain synchronized with the screen definition.

## Required functionality

Implement:

- Nested component tree.
- Parent-child relationships.
- Expand and collapse.
- Component selection.
- Selection synchronization.
- Component identification.
- Empty hierarchy state.
- Contextual actions.

## Structural operations

Where supported by the existing operation architecture, implement:

- Reorder components.
- Move components between parents.
- Remove components.
- Duplicate components.
- Copy components.
- Paste components.
- Rename editor-level labels.
- Multi-selection where appropriate.

Ensure operations preserve valid component relationships.

A component must not become its own descendant.

Do not allow invalid tree structures.

Do not directly mutate the screen definition outside the established operation pattern.

---

# 10. Inspector and property editing

The inspector must be metadata-driven.

It should not require manually authored forms for every component.

Use existing metadata to determine available component parameters.

## Required functionality

Implement appropriate property editors for supported parameter types.

Examples:

| Parameter type | Editor |
|---|---|
| String | Text input |
| Number | Numeric input |
| Boolean | Toggle or checkbox |
| Enum | Select |
| Color | Color selector |
| Dimension | Dimension editor |
| Responsive value | Responsive editor |
| Content | Content editor where supported |

The inspector should support:

- Component identification.
- Component description.
- Parameter grouping where metadata supports it.
- Default values.
- Required parameter indication.
- Property updates.
- Validation feedback.
- Resetting values.
- Empty selection state.
- Unsupported parameter presentation.

## Property updates

When a property changes:

1. Update the appropriate component definition.
2. Preserve other component properties.
3. Validate the change where applicable.
4. Notify Designer state.
5. Refresh the canvas.
6. Preserve selection.

Avoid unnecessarily rebuilding the entire screen for every keystroke if the architecture supports more targeted updates.

## Content parameters

Treat content parameters carefully.

A component's content or child content is not automatically equivalent to an ordinary property.

Preserve the distinction between:

- Component parameters.
- Child components.
- RenderFragment or equivalent content.
- Structured content definitions.

Do not invent serialization behavior for content types.

---

# 11. Layout editing

Layout editing is one of the most important capabilities of Lattice Designer.

Developers should be able to configure layout components visually.

Use the actual metadata and supported parameters exposed by the Design System.

Support the layout capabilities available in the existing components.

Examples include:

- Stack.
- Grid.
- Container.
- Overlay.
- Split.
- Other supported layout components.

## Layout configuration

Where supported, expose:

- Direction.
- Alignment.
- Justification.
- Gap.
- Padding.
- Margin.
- Width.
- Height.
- Minimum dimensions.
- Maximum dimensions.
- Wrapping.
- Responsive behavior.
- Grid columns.
- Grid rows.
- Grid auto-flow.
- Overlay positioning.
- Layering.
- Positioning.

Do not expose unsupported parameters.

Do not hardcode layout behavior into the Designer.

The Design System component metadata remains authoritative.

## Visual layout feedback

The canvas should make layout structure understandable.

Where practical, provide:

- Layout boundaries.
- Grid guides.
- Alignment guides.
- Spacing indicators.
- Parent boundaries.
- Child boundaries.

These indicators should be editor overlays rather than changes to the rendered component.

---

# 12. Responsive design

The Designer must allow users to understand how a screen behaves across different viewport sizes.

Implement:

- Viewport presets.
- Custom viewport dimensions.
- Breakpoint selection where supported.
- Responsive property editing where supported.
- Viewport-specific preview.
- Clear breakpoint indicators.
- Responsive layout inspection.

Do not assume that every component supports every responsive parameter.

Read actual metadata.

The Designer should distinguish between:

1. The viewport being previewed.
2. The responsive values defined by the screen.
3. The underlying component's supported responsive behavior.

Do not invent responsive capabilities that the runtime does not support.

---

# 13. Undo and redo

Implement an editing history system within the Designer.

Support undo and redo for meaningful editing operations.

Examples:

- Component insertion.
- Component removal.
- Component duplication.
- Property updates.
- Component reordering.
- Parent changes.
- Screen-level editing operations where appropriate.

The history mechanism should work with the existing operation architecture.

Each history entry should preserve enough information to reverse and reapply the operation.

Avoid implementing history by taking uncontrolled full-screen snapshots after every UI event.

Consider:

- Operation identity.
- Previous state.
- New state.
- Execution order.
- Undo behavior.
- Redo behavior.
- History invalidation.
- Grouped operations.

Ensure undo and redo do not lose selection or produce invalid screen definitions.

---

# 14. Clipboard and duplication

Implement component clipboard functionality.

Support:

- Copy.
- Cut.
- Paste.
- Duplicate.

Preserve component configuration when copying.

Generate new component identifiers when duplicating nodes.

Ensure descendants receive appropriate new identifiers as well.

Do not reuse identifiers between different component instances.

Clipboard operations must preserve valid parent-child relationships.

Where the operating system clipboard is used, do not expose internal data in an unsafe or undocumented format.

---

# 15. Keyboard shortcuts

Implement common editor shortcuts.

Examples:

| Action | Shortcut |
|---|---|
| Undo | Ctrl/Cmd + Z |
| Redo | Ctrl/Cmd + Shift + Z |
| Copy | Ctrl/Cmd + C |
| Cut | Ctrl/Cmd + X |
| Paste | Ctrl/Cmd + V |
| Duplicate | Ctrl/Cmd + D |
| Delete | Delete / Backspace |
| Save | Ctrl/Cmd + S |
| Zoom in | Ctrl/Cmd + Plus |
| Zoom out | Ctrl/Cmd + Minus |
| Fit canvas | Ctrl/Cmd + 0 |

Respect text input focus.

Typing into an inspector input must not trigger editor shortcuts.

Provide a shortcut reference interface.

Avoid registering duplicate global keyboard listeners.

---

# 16. Contextual actions

Provide context menus where they improve discoverability.

Potential targets:

- Canvas.
- Component.
- Hierarchy node.
- Palette item.
- Panel.
- Screen.

Actions may include:

- Select.
- Copy.
- Cut.
- Paste.
- Duplicate.
- Delete.
- Move.
- Expand.
- Collapse.
- Reset property.

Only display actions that are valid in the current context.

Use existing Design System menus and contextual components.

---

# 17. Validation and diagnostics

The Designer should communicate problems before a screen is considered ready.

Consume existing SDUI validation capabilities.

Implement a Designer-facing diagnostics experience.

Display:

- Invalid screen definitions.
- Unknown component errors.
- Unsupported parameter errors.
- Invalid parameter values.
- Missing required values.
- Invalid component relationships where detectable.
- Rendering errors.

Diagnostics should include:

- Severity.
- Message.
- Relevant component.
- Relevant property.
- Actionable context.

Allow users to navigate to the affected component where possible.

Do not duplicate the SDUI validator.

The Designer is responsible for presenting validation results and helping users resolve them.

---

# 18. Preview mode

Implement a preview mode that allows users to inspect the screen without editing overlays.

Preview should:

- Render the active screen.
- Hide selection outlines.
- Hide editor-only guides.
- Hide resize handles.
- Preserve the selected viewport.
- Support returning to editing.

Where supported by existing runtime behavior, preview may allow basic interaction with the rendered screen.

Do not create a second component renderer.

Use the existing rendering integration.

---

# 19. Screen and project organization

Prepare the Designer for managing multiple screens.

Support screen navigation and organization using the existing models.

Potential capabilities include:

- Screen list.
- Screen creation.
- Rename.
- Delete.
- Active screen selection.
- Screen duplication.
- Screen metadata editing.
- Screen-level settings.

Do not invent project persistence.

If persistence does not currently exist, keep the Designer's in-memory functionality correct and document the limitation.

Do not implement backend or persistence services outside the Designer project.

---

# 20. Reusable compositions

Prepare for reusable component groups or compositions.

Potential capabilities:

- Group components.
- Ungroup components.
- Create reusable composition.
- Insert reusable composition.
- Edit reusable composition.
- Display composition hierarchy.

Only implement persistence or shared reusable definitions if existing infrastructure supports them.

Otherwise, implement local editing behavior where valid and document the missing dependency.

Do not create a second SDUI definition system.

---

# 21. Interaction configuration

The Designer should be prepared to configure component interactions when the underlying SDUI model supports them.

Potential interactions include:

- Click.
- Navigation.
- Open dialog.
- Open sheet.
- Toggle visibility.
- Update state.
- Submit form.
- Other supported actions.

Inspect existing models and metadata before implementing interaction editors.

Do not invent a new action schema.

If interactions are not represented in the existing SDUI model, document the limitation instead of modifying SDUI.

---

# 22. Animation configuration

The Designer should eventually allow developers to configure supported visual animations.

Potential capabilities:

- Component entrance animations.
- Exit animations.
- Transition animations.
- Delays.
- Duration.
- Easing.
- Staggered or cascading animation.
- Trigger selection.

Inspect existing animation capabilities first.

The Designer may provide an editor UI only for animation definitions supported by existing infrastructure.

Do not invent a runtime animation system or modify shared components.

---

# 23. Asset management

Prepare an asset experience for the Designer.

Potential asset types:

- Images.
- Icons.
- Fonts.
- Other supported visual resources.

Potential functionality:

- Asset browsing.
- Asset search.
- Asset selection.
- Asset preview.
- Asset insertion into supported components.

Use existing resource and asset APIs where available.

Do not create a backend asset service.

Do not invent storage behavior.

---

# 24. Design tokens and styling inspection

The Designer should make supported visual properties easy to inspect.

Where the Design System exposes relevant parameters, support:

- Colors.
- Typography.
- Spacing.
- Dimensions.
- Borders.
- Radius.
- Surface styles.
- Shadows.
- Other supported visual properties.

Use existing Design System tokens.

Do not introduce a competing token system.

## Color system

The existing `color.json` in Design System resources is the authoritative color palette.

Locate and inspect the actual file.

The Designer must consume existing color values and exposed tokens.

All Designer-specific semantic mappings must remain in `Lattice.Designer`.

Do not modify:

- `color.json`.
- Design System color generation.
- Design System color registry.
- Shared theme infrastructure.

Provide intentional light and dark presentation using the existing theme mechanism.

Use semantic Designer-local roles for:

- Workspace.
- Toolbar.
- Panels.
- Canvas.
- Artboard.
- Hierarchy.
- Inspector.
- Selection.
- Focus.
- Hover.
- Drag/drop.
- Feedback.
- Overlays.

Target WCAG 2.2 AA contrast.

---

# 25. Responsive workspace and panel behavior

The Designer itself must remain usable at different application window sizes.

Implement:

- Responsive panel arrangement.
- Panel resizing where appropriate.
- Panel collapse.
- Panel scrolling.
- Toolbar overflow.
- Appropriate canvas minimum dimensions.
- Inspector scrolling.
- Palette scrolling.
- Hierarchy scrolling.

Do not confuse the Designer's responsive layout with the responsive layout of the screen being designed.

They are separate systems.

---

# 26. Accessibility

The Designer must be accessible.

Implement:

- Keyboard navigation.
- Focus management.
- Visible focus states.
- Appropriate accessible labels.
- Semantic controls.
- Accessible menus.
- Accessible dialogs.
- Clear validation messages.
- Non-color state indicators.
- Reasonable tab order.

Target WCAG 2.2 AA for contrast and relevant interaction behavior.

---

# 27. Performance

The Designer should remain responsive as screens become more complex.

Consider:

- Avoiding unnecessary full-tree rendering.
- Avoiding repeated metadata discovery.
- Avoiding redundant state notifications.
- Efficient hierarchy rendering.
- Efficient canvas updates.
- Stable component identifiers.
- Appropriate component keys.
- Efficient inspector updates.
- Avoiding unnecessary JavaScript interop.

Do not introduce premature caching or complicated optimization infrastructure.

Measure or identify the actual bottleneck first.

---

# 28. Designer color and visual design standards

The Designer should feel like a premium enterprise application.

Maintain:

- Consistent spacing.
- Consistent typography.
- Consistent semantic colors.
- Clear visual hierarchy.
- Restrained borders.
- Appropriate surface elevation.
- Consistent control sizing.
- Predictable hover and focus states.
- Meaningful motion.

Avoid:

- Excessive gradients.
- Neumorphism.
- Excessive shadows.
- Unnecessary animation.
- Random accent colors.
- Hardcoded palette values.
- Inconsistent component styling.

Use the existing Design System components wherever possible.

---

# 29. Implementation architecture

Keep the Designer modular.

Prefer separate responsibilities for:

- Workspace.
- Canvas.
- Palette.
- Hierarchy.
- Inspector.
- Toolbar.
- Screen management.
- Editing operations.
- Selection.
- Clipboard.
- History.
- Viewport configuration.
- Diagnostics.
- Preview.
- Designer-local presentation and styling.

Use the existing state and operation architecture.

Do not create abstractions without a clear purpose.

Do not duplicate infrastructure already provided by dependencies.

Do not turn the Designer into a second implementation of the SDUI engine.

---

# 30. Implementation strategy

Do not attempt to implement every feature in one enormous change.

Work in phases.

Each phase must leave the project in a buildable state.

## Phase 1 — Foundation

- Inspect architecture.
- Verify baseline build.
- Understand state management.
- Understand operations.
- Understand screen definitions.
- Understand rendering.
- Understand metadata.
- Establish Designer-local UI conventions.
- Establish Designer-local semantic colors.

## Phase 2 — Core workspace

- Complete workspace composition.
- Complete toolbar structure.
- Complete panel behavior.
- Complete empty states.
- Complete selection synchronization.

## Phase 3 — Screen and component composition

- Screen creation.
- Root layout selection.
- Component palette.
- Component insertion.
- Nested composition.
- Canvas rendering.
- Hierarchy synchronization.

## Phase 4 — Inspector

- Metadata-driven property discovery.
- Parameter editors.
- Property updates.
- Validation feedback.
- Content handling.

## Phase 5 — Visual editing

- Canvas selection.
- Hover indicators.
- Component boundaries.
- Reordering.
- Drag and drop.
- Contextual actions.
- Component removal.
- Duplication.

## Phase 6 — Layout and responsive editing

- Layout property editors.
- Grid configuration.
- Stack configuration.
- Container configuration.
- Overlay configuration.
- Responsive viewport.
- Breakpoint-aware editing where supported.

## Phase 7 — Editing productivity

- Undo.
- Redo.
- Clipboard.
- Duplicate.
- Keyboard shortcuts.
- Multi-selection where appropriate.

## Phase 8 — Preview and diagnostics

- Preview mode.
- Validation presentation.
- Rendering errors.
- Diagnostic navigation.

## Phase 9 — Advanced capabilities

- Reusable compositions.
- Interaction configuration.
- Animation configuration.
- Asset management.
- Advanced screen organization.

Implement these only to the extent supported by existing infrastructure.

Document dependency limitations.

## Phase 10 — Polish and verification

- Consistent colors.
- Light and dark themes.
- Accessibility.
- Responsive workspace.
- Performance.
- Empty states.
- Error states.
- Build verification.
- End-to-end editing verification.

---

# 31. Definition of done

Lattice Designer is not complete merely because the application builds or the workspace looks attractive.

A feature is complete only when:

1. It has a usable UI.
2. It is connected to real Designer state.
3. It uses the appropriate operation or service.
4. It respects screen definition structure.
5. It preserves existing rendering behavior.
6. It handles invalid states.
7. It provides appropriate user feedback.
8. It has been verified.

The overall Designer is complete when users can construct, inspect, configure, rearrange, validate, and preview screens through a coherent visual environment.

---

# 32. Agent working rules

Follow these rules throughout development.

1. Inspect before implementing.
2. Understand the current architecture before changing it.
3. Modify only `Lattice.Designer`.
4. Treat other projects as read-only.
5. Reuse existing infrastructure.
6. Never invent unsupported metadata or SDUI capabilities.
7. Never implement fake controls.
8. Never leave important buttons without real behavior.
9. Never bypass the existing operation architecture.
10. Never assume the root component is Stack.
11. Never duplicate the component registry.
12. Never duplicate the SDUI renderer.
13. Keep the project buildable after each meaningful phase.
14. Verify actual behavior.
15. Document blockers explicitly.
16. Avoid unrelated refactoring.
17. Prefer small, coherent changes.
18. Do not stop after producing a plan when implementation is possible.

When beginning a new phase:

- Inspect the relevant code.
- Identify the current implementation.
- Identify missing behavior.
- Propose the implementation.
- Make the changes.
- Build and verify.
- Report what is complete and what remains.

When a phase is complete, continue to the next logical phase unless a genuine blocker requires clarification.

---

# 33. Final objective

Build Lattice Designer into a complete visual screen composition environment.

The Designer should allow developers to create screens visually, compose layouts, add and configure components, understand component relationships, manage responsive behavior, edit efficiently, inspect validation results, and preview their work.

The implementation must be real, maintainable, extensible, and consistent with the existing Lattice architecture.

**You are responsible for completing Lattice Designer — not modifying the platform projects on which it depends.**
