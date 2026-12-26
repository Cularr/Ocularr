import { arrayMove } from '@dnd-kit/helpers';
import { DragDropProvider, DragEndEvent } from '@dnd-kit/react';
import { isSortable } from '@dnd-kit/react/sortable';
import React, { Fragment, ReactNode, useCallback } from 'react';
import FormInputHelpText from 'Components/Form/FormInputHelpText';
import FormRow from 'Components/Form/FormRow';
import { Failure } from 'typings/pending';
import styles from './ProfileItems.module.css';

export interface ProfileItemProps<T> {
  index: number;
  isFirst: boolean;
  isLast: boolean;
  onItemChange: (index: number, change: Partial<T>) => void;
  onMove: (index: number, offset: number) => void;
}

interface ProfileItemsProps<T> {
  items: T[];
  helpText: string;
  errors?: Failure[];
  warnings?: Failure[];
  getKey: (item: T) => string;
  renderItem: (item: T, props: ProfileItemProps<T>) => ReactNode;
  onChange: (items: T[]) => void;
}

function ProfileItems<T extends object>({
  items,
  helpText,
  errors = [],
  warnings = [],
  getKey,
  renderItem,
  onChange,
}: ProfileItemsProps<T>) {
  const handleItemChange = useCallback(
    (index: number, change: Partial<T>) => {
      onChange(
        items.map((item, i) => (i === index ? { ...item, ...change } : item))
      );
    },
    [items, onChange]
  );

  const handleMove = useCallback(
    (index: number, offset: number) => {
      const nextIndex = index + offset;

      if (nextIndex < 0 || nextIndex >= items.length) {
        return;
      }

      onChange(arrayMove(items, index, nextIndex));
    },
    [items, onChange]
  );

  const handleDragEnd = useCallback(
    (event: DragEndEvent) => {
      const { source } = event.operation;

      if (
        event.canceled ||
        !isSortable(source) ||
        source.initialIndex === source.index
      ) {
        return;
      }

      onChange(arrayMove(items, source.initialIndex, source.index));
    },
    [items, onChange]
  );

  return (
    <FormRow layout="stacked">
      <FormInputHelpText text={helpText} />

      {errors.map((error, index) => {
        return (
          <FormInputHelpText
            key={index}
            text={error.message}
            isError={true}
            isCheckInput={false}
          />
        );
      })}

      {warnings.map((warning, index) => {
        return (
          <FormInputHelpText
            key={index}
            text={warning.message}
            isWarning={true}
            isCheckInput={false}
          />
        );
      })}

      <DragDropProvider onDragEnd={handleDragEnd}>
        <div className={styles.items}>
          {items.map((item, index) => (
            <Fragment key={getKey(item)}>
              {renderItem(item, {
                index,
                isFirst: index === 0,
                isLast: index === items.length - 1,
                onItemChange: handleItemChange,
                onMove: handleMove,
              })}
            </Fragment>
          ))}
        </div>
      </DragDropProvider>
    </FormRow>
  );
}

export default ProfileItems;
