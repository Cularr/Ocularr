import React, { useCallback } from 'react';
import Icon from 'Components/Icon';
import Button from 'Components/Link/Button';
import Menu from 'Components/Menu/Menu';
import MenuContent from 'Components/Menu/MenuContent';
import MenuItem from 'Components/Menu/MenuItem';
import { icons, kinds, sizes } from 'Helpers/Props';
import { getEditionName } from 'Series/Edit/getEditionOptions';
import translate from 'Utilities/String/translate';
import { MoveTarget } from 'Work/getEditionSource';
import { useMoveWorkFilesToEdition } from 'WorkFile/useWorkFiles';
import { useAvailableWorkFilesById } from 'WorkFile/WorkFileProvider';
import styles from './WorkFileEditionMenu.module.css';

interface WorkFileEditionMenuItemProps {
  workFileId: number;
  target: MoveTarget;
  chapterTerm?: string;
}

function WorkFileEditionMenuItem({
  workFileId,
  target,
  chapterTerm,
}: WorkFileEditionMenuItemProps) {
  const { edition, workFileIds } = target;
  const { moveToEdition } = useMoveWorkFilesToEdition();
  const swapFiles = useAvailableWorkFilesById(workFileIds);

  const handlePress = useCallback(() => {
    moveToEdition({ workFileIds: [workFileId], collectionId: edition.id });
  }, [workFileId, edition, moveToEdition]);

  const name = getEditionName(edition, chapterTerm);
  const swapText = swapFiles.length
    ? translate('SwapWithFile', {
        fileName: swapFiles
          .map(({ relativePath }) => relativePath.split(/[\\/]/).pop())
          .join(', '),
      })
    : undefined;

  return (
    <MenuItem
      title={swapText ? `${name}\n${swapText}` : name}
      onPress={handlePress}
    >
      <div className={styles.item}>
        <span className={styles.name}>{name}</span>
        {swapText ? <span className={styles.swap}>{swapText}</span> : null}
      </div>
    </MenuItem>
  );
}

interface WorkFileEditionMenuProps {
  className: string;
  workFileId: number;
  targets: MoveTarget[];
  chapterTerm?: string;
}

function WorkFileEditionMenu({
  className,
  workFileId,
  targets,
  chapterTerm,
}: WorkFileEditionMenuProps) {
  if (!targets.length) {
    return null;
  }

  return (
    <Menu alignMenu="right">
      <Button
        className={className}
        kind={kinds.DEFAULT}
        size={sizes.SMALL}
        outline={true}
        title={translate('ChangeEdition')}
        aria-label={translate('ChangeEdition')}
      >
        <Icon name={icons.EDITIONS} size={13} />
      </Button>

      <MenuContent>
        {targets.map((target) => (
          <WorkFileEditionMenuItem
            key={target.edition.id}
            workFileId={workFileId}
            target={target}
            chapterTerm={chapterTerm}
          />
        ))}
      </MenuContent>
    </Menu>
  );
}

export default WorkFileEditionMenu;
