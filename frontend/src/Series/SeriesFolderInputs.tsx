import React from 'react';
import FormInput from 'Components/Form/FormInput';
import FormInputHelpText from 'Components/Form/FormInputHelpText';
import FormLabel from 'Components/Form/FormLabel';
import FormRow from 'Components/Form/FormRow';
import { inputTypes, sizes } from 'Helpers/Props';
import { InputChanged } from 'typings/inputs';
import { PendingSection } from 'typings/pending';
import translate from 'Utilities/String/translate';

type FolderSetting = PendingSection<{ folder: boolean }>['folder'];

const FOLDERS = [
  {
    name: 'volumeFolder',
    label: 'VolumeFolder',
    editLabel: 'UseVolumeFolder',
    helpText: 'UseVolumeFolderHelpText',
  },
  {
    name: 'editionFolder',
    label: 'EditionFolder',
    editLabel: 'UseEditionFolder',
    helpText: 'UseEditionFolderHelpText',
  },
] as const;

interface SeriesFolderInputsProps {
  volumeFolder: FolderSetting;
  editionFolder: FolderSetting;
  isEdit?: boolean;
  onInputChange: (change: InputChanged<boolean>) => void;
}

function SeriesFolderInputs({
  volumeFolder,
  editionFolder,
  isEdit = false,
  onInputChange,
}: SeriesFolderInputsProps) {
  const size = isEdit ? sizes.MEDIUM : sizes.SMALL;
  const values = { volumeFolder, editionFolder };

  return (
    <>
      {FOLDERS.map(({ name, label, editLabel, helpText }) => (
        <FormRow key={name} size={size}>
          <FormLabel>
            {isEdit ? translate(editLabel) : translate(label)}
          </FormLabel>

          {isEdit ? <FormInputHelpText text={translate(helpText)} /> : null}
          <FormInput
            type={inputTypes.CHECK}
            name={name}
            {...values[name]}
            onChange={onInputChange}
          />
        </FormRow>
      ))}
    </>
  );
}

export default SeriesFolderInputs;
