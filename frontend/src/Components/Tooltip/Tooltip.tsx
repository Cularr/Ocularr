import {
  arrow,
  autoUpdate,
  flip,
  FloatingArrow,
  FloatingFocusManager,
  FloatingNode,
  FloatingPortal,
  FloatingTree,
  offset,
  Placement,
  safePolygon,
  shift,
  size,
  useClick,
  useDismiss,
  useFloating,
  useFloatingNodeId,
  useFloatingParentNodeId,
  useFocus,
  useHover,
  useInteractions,
  useRole,
} from '@floating-ui/react';
import classNames from 'classnames';
import React, { useCallback, useRef, useState } from 'react';
import { kinds } from 'Helpers/Props';
import { Kind } from 'Helpers/Props/kinds';
import { isMobile } from 'Utilities/browser';
import styles from './Tooltip.module.css';

const VIEWPORT_PADDING = 10;

export interface TooltipProps {
  accessibleLabel?: string;
  className?: string;
  bodyClassName?: string;
  anchor: React.ReactNode;
  tooltip: string | React.ReactNode;
  contentRole?: 'dialog' | 'tooltip';
  isAnchorFocusable?: boolean;
  isDisabled?: boolean;
  kind?: Extract<Kind, 'default' | 'inverse'>;
  position?: Placement;
  canFlip?: boolean;
  onOpenChange?: (isOpen: boolean) => void;
}

function TooltipNode(props: TooltipProps) {
  const {
    accessibleLabel,
    className,
    bodyClassName = styles.body,
    anchor,
    tooltip,
    contentRole = 'tooltip',
    isAnchorFocusable = true,
    isDisabled = false,
    kind = kinds.DEFAULT,
    position,
    canFlip = true,
    onOpenChange,
  } = props;

  const [isOpen, setIsOpen] = useState(false);

  const handleOpenChange = useCallback(
    (open: boolean) => {
      setIsOpen(open);
      onOpenChange?.(open);
    },
    [onOpenChange]
  );
  const isTooltipOpen = isOpen && !isDisabled;

  const arrowRef = useRef(null);
  const nodeId = useFloatingNodeId();

  const { refs, context, floatingStyles } = useFloating({
    nodeId,
    middleware: [
      offset({ mainAxis: 10 }),
      flip({
        crossAxis: canFlip ? 'alignment' : false,
        mainAxis: canFlip,
        fallbackAxisSideDirection: 'start',
        padding: VIEWPORT_PADDING,
      }),
      shift({ padding: VIEWPORT_PADDING }),
      size({
        padding: VIEWPORT_PADDING,
        apply({ availableWidth, availableHeight, elements }) {
          Object.assign(elements.floating.style, {
            maxWidth: `${Math.max(0, availableWidth)}px`,
            maxHeight: `${Math.max(0, availableHeight)}px`,
          });
        },
      }),
      arrow({
        element: arrowRef,
      }),
    ],
    open: isTooltipOpen,
    placement: position,
    whileElementsMounted: autoUpdate,
    onOpenChange: handleOpenChange,
  });

  const click = useClick(context, {
    enabled: isMobile() || contentRole === 'dialog',
  });
  const dismiss = useDismiss(context);
  const focus = useFocus(context, {
    enabled: contentRole === 'tooltip',
  });
  const hover = useHover(context, {
    handleClose: safePolygon(),
  });
  const role = useRole(context, { role: contentRole });

  const { getReferenceProps, getFloatingProps } = useInteractions([
    click,
    dismiss,
    focus,
    hover,
    role,
  ]);

  const floatingContent = (
    <div
      ref={refs.setFloating}
      className={styles.tooltipContainer}
      style={floatingStyles}
      {...getFloatingProps()}
    >
      <FloatingArrow
        ref={arrowRef}
        className={classNames(styles.arrow, styles[kind])}
        style={{ transform: 'translateY(-1px)' }}
        context={context}
        strokeWidth={1}
      />
      <div className={classNames(styles.tooltip, styles[kind])}>
        <div className={bodyClassName}>{tooltip}</div>
      </div>
    </div>
  );

  return (
    <>
      <span
        ref={refs.setReference}
        {...getReferenceProps({
          'aria-label': accessibleLabel,
          role: contentRole === 'dialog' ? 'button' : undefined,
          tabIndex: isAnchorFocusable ? 0 : undefined,
        })}
        className={classNames(styles.reference, className)}
      >
        {anchor}
      </span>
      <FloatingNode id={nodeId}>
        {isTooltipOpen ? (
          <FloatingPortal id="portal-root">
            {contentRole === 'dialog' ? (
              <FloatingFocusManager
                context={context}
                initialFocus={-1}
                modal={false}
                order={['reference', 'content']}
              >
                {floatingContent}
              </FloatingFocusManager>
            ) : (
              floatingContent
            )}
          </FloatingPortal>
        ) : null}
      </FloatingNode>
    </>
  );
}

function Tooltip(props: TooltipProps) {
  const parentId = useFloatingParentNodeId();

  if (parentId === null) {
    return (
      <FloatingTree>
        <TooltipNode {...props} />
      </FloatingTree>
    );
  }

  return <TooltipNode {...props} />;
}

export default Tooltip;
